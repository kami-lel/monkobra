using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Playledger;
using UnityEngine;

/// <summary>
/// The cloud half of analytics: writes 1 Firestore document per run under
/// <c>analyticsRuns</c>, as the player's anonymous identity. A write that
/// fails stays queued in memory, its newest copy only, and goes again w/ the
/// next upload; gameplay never waits.
/// </summary>
public sealed class AnalyticsUploader {
    // Public Methods  #########################################################
    /// <param name="config">a config w/
    /// <see cref="FirebaseConfig.HasProject"/></param>
    public AnalyticsUploader(FirebaseConfig config) {
        rest = new FirebaseRestClient(config);
    }

    /// <summary>
    /// queues <paramref name="run"/> as it stands and sends what is queued;
    /// returns at once
    /// </summary>
    /// <param name="session">session holding the run</param>
    /// <param name="now">moment a run still open ends at</param>
    public void Upload(SessionData session, RunData run, DateTime now) {
        int number = session.Runs.IndexOf(run) + 1;
        if (number < 1) {
            return;
        }

        string json;
        try {
            json = BuildJson(session, run, now);
        } catch (Exception e) {
            Debug.LogWarning("Analytics:\tfail to build run upload: " + e);
            return;
        }
        if (json.Length > MAX_JSON_CHARS) {
            Debug.LogWarning("Analytics:\trun " + number + " too large to "
                + "upload: " + json.Length + " chars");
            return;
        }

        pending[number] = new Fields {
            sessionStart = Wrap(session.StartClock.ToString(
                SESSION_FORMAT, CultureInfo.InvariantCulture)),
            run = new IntegerValue {
                integerValue = number.ToString(CultureInfo.InvariantCulture)
            },
            appVersion = Wrap(session.AppVersion),
            source = Wrap(Source),
            platform = Wrap(Application.platform.ToString()),
            json = Wrap(json)
        };
        if (!isSending) {
            _ = SendPending();
        }
    }

    // private members  ########################################################
    private const string COLLECTION = "/analyticsRuns/";
    private const string SESSION_FORMAT = "yyyy-MM-dd_HH_mm_ss";
    // the access rules refuse longer; a document holds at most 1 MiB
    private const int MAX_JSON_CHARS = 500000;
    // an ID token lasts 1 h, so a new one is taken a bit earlier; s
    private const float TOKEN_LIFE_S = 3000f;

    private readonly FirebaseRestClient rest;
    // newest unsent copy of each run, by run number
    private readonly SortedDictionary<int, Fields> pending =
        new SortedDictionary<int, Fields>();
    private bool isSending;
    // real time the token runs out, 0 while there is none
    private float tokenEndTime;

    private static string Source {
        get {
#if UNITY_EDITOR
            return "editor";
#else
            return Debug.isDebugBuild ? "development" : "release";
#endif
        }
    }

    // private methods  ########################################################
    // the playledger JSON of a session holding this 1 run
    private static string BuildJson(
        SessionData session, RunData run, DateTime now
    ) {
        SessionData single = new SessionData {
            StartClock = session.StartClock,
            Title = session.Title,
            AppVersion = session.AppVersion
        };
        single.Runs.Add(run);

        return PlayledgerJson.Build(
            MonkobraReport.BuildSpec(),
            MonkobraReport.BuildSession(single, now)
        );
    }

    // sends until the queue is empty or a write fails
    private async Task SendPending() {
        isSending = true;
        try {
            while (pending.Count > 0) {
                int number = FirstPending();
                Fields fields = pending[number];
                await Write(number, fields);
                // a newer copy queued during the write still has to go
                if (pending[number] == fields) {
                    pending.Remove(number);
                }
            }
        } catch (Exception e) {
            // the token may be what failed, so the next try signs in again
            tokenEndTime = 0f;
            Debug.LogWarning("Analytics:\tupload failed, retried at the next "
                + "one: " + e.Message);
        } finally {
            isSending = false;
        }
    }

    private int FirstPending() {
        foreach (int number in pending.Keys) {
            return number;
        }

        return 0;
    }

    // creates or replaces the run's document, stamped w/ the server time
    private async Task Write(int number, Fields fields) {
        if (Time.realtimeSinceStartup >= tokenEndTime) {
            await rest.SignIn();
            tokenEndTime = Time.realtimeSinceStartup + TOKEN_LIFE_S;
        }

        fields.uid = Wrap(rest.UserId);
        RunDocument document = new RunDocument {
            name = rest.DocumentRoot + COLLECTION + rest.UserId + "_"
                + fields.sessionStart.stringValue + "_"
                + number.ToString(CultureInfo.InvariantCulture),
            fields = fields
        };
        string commit = "{\"writes\":[{\"update\":"
            + JsonUtility.ToJson(document)
            + ",\"updateTransforms\":[{\"fieldPath\":\"updatedAt\","
            + "\"setToServerValue\":\"REQUEST_TIME\"}]}]}";
        await rest.Send(
            rest.FirestoreUrl + rest.DocumentRoot + ":commit", commit, true
        );
    }

    private static StringValue Wrap(string value) {
        return new StringValue { stringValue = value };
    }

    // REST wire types: public fields are required by Unity's JSON serializer
    [Serializable]
    private sealed class RunDocument {
        public string name;
        public Fields fields;
    }

    // exactly the fields the access rules allow, w/o the server's updatedAt
    [Serializable]
    private sealed class Fields {
        public StringValue uid;
        public StringValue sessionStart;
        public IntegerValue run;
        public StringValue appVersion;
        public StringValue source;
        public StringValue platform;
        public StringValue json;
    }

    [Serializable]
    private sealed class StringValue {
        public string stringValue;
    }

    [Serializable]
    private sealed class IntegerValue {
        public string integerValue;
    }
}
