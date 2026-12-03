using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Leaderboard requests over <see cref="FirebaseRestClient"/>.
/// Saves a pending personal best before networking; retries on the next loss.
/// </summary>
public sealed class FirebaseLeaderboardClient {
    // Public Members  #########################################################
    public sealed class Result {
        public LeaderboardEntry[] Entries;
        public long PersonalBest;
    }

    // Public Methods  #########################################################
    public FirebaseLeaderboardClient(
        FirebaseConfig config, PlayerNameConfig names
    ) {
        rest = new FirebaseRestClient(config);
        this.names = names;
    }

    public long RememberScore(string board, long score) {
        string key = rest.PreferencePrefix + board + ".best";
        long.TryParse(PlayerPrefs.GetString(key, "0"),
            NumberStyles.Integer, CultureInfo.InvariantCulture, out long old);
        long best = Math.Max(old, Math.Max(0L, score));
        PlayerPrefs.SetString(key, best.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.Save();
        return best;
    }

    public string PlayerName =>
        PlayerPrefs.GetString(rest.PreferencePrefix + "name");

    /// <returns>the saved name, or a new random one, saved on this device
    /// when none is valid yet</returns>
    public string EnsureName() {
        if (TryNormalizeName(PlayerName, out string saved)) {
            return saved;
        }
        string name = names.PickName();
        RememberName(name);
        return name;
    }

    public static bool TryNormalizeName(string name, out string normalized) {
        normalized = (name ?? "").Trim();
        // Matches the shipped font's Latin glyphs and prevents markup/control
        // characters. Display names are labels, never authentication keys.
        return Regex.IsMatch(normalized, "^[A-Za-z0-9][A-Za-z0-9 _-]{0,15}$");
    }

    public bool RememberName(string name) {
        if (!TryNormalizeName(name, out string normalized)) {
            return false;
        }
        PlayerPrefs.SetString(rest.PreferencePrefix + "name", normalized);
        PlayerPrefs.Save();
        return true;
    }

    public async Task<Result> SubmitAndLoad(
        string board, long score, int limit
    ) {
        if (board != "normal" && board != "hardcore") {
            throw new ArgumentException("Unknown leaderboard.", nameof(board));
        }
        limit = Math.Max(1, Math.Min(10, limit));
        RememberScore(board, score);
        // One score write at a time, including across scene loads.
        await requests.WaitAsync();
        try {
            await rest.SignIn();
            long best = RememberScore(board, score);
            string userId = rest.UserId;
            string parent = rest.DocumentRoot + "/leaderboards/" + board;
            string playerDocument = parent + "/scores/" + userId;
            string displayName = EnsureName();
            NameDocument document = new NameDocument {
                name = playerDocument,
                fields = new NameFields {
                    displayName = new StringValue { stringValue = displayName }
                }
            };
            // The server's maximum transform keeps a higher score even when
            // two clients submit out of order. The mask preserves that score.
            string commit = "{\"writes\":[{\"update\":"
                + JsonUtility.ToJson(document)
                + ",\"updateMask\":{\"fieldPaths\":[\"displayName\"]},"
                + "\"updateTransforms\":[{\"fieldPath\":\"score\","
                + "\"maximum\":{\"integerValue\":\""
                + best.ToString(CultureInfo.InvariantCulture) + "\"}}]}]}";
            await rest.Send(
                rest.FirestoreUrl + rest.DocumentRoot + ":commit", commit,
                true
            );
            string query = "{\"structuredQuery\":{\"from\":[{"
                + "\"collectionId\":\"scores\"}],\"orderBy\":[{\"field\":{"
                + "\"fieldPath\":\"score\"},\"direction\":\"DESCENDING\"}],"
                + "\"limit\":" + limit + "}}";
            string response = await rest.Send(
                rest.FirestoreUrl + parent + ":runQuery", query, true
            );
            QueryResults parsed = JsonUtility.FromJson<QueryResults>(
                "{\"items\":" + response + "}"
            );
            List<LeaderboardEntry> entries =
                new List<LeaderboardEntry>();
            bool foundPlayer = false;
            foreach (QueryResult row in parsed.items) {
                Document item = row.document;
                if (item == null || string.IsNullOrEmpty(item.name)) {
                    continue; // Firestore's empty-result readTime envelope.
                }
                long value = ReadScore(item);
                bool isPlayer = item.name == playerDocument;
                if (isPlayer) {
                    best = Math.Max(best, value);
                    foundPlayer = true;
                }
                entries.Add(new LeaderboardEntry(
                    item.fields.displayName.stringValue, value, isPlayer,
                    entries.Count
                ));
            }
            if (!foundPlayer) {
                string ownJson = await rest.Send(
                    rest.FirestoreUrl + playerDocument, null, true
                );
                best = Math.Max(best,
                    ReadScore(JsonUtility.FromJson<Document>(ownJson)));
            }
            RememberScore(board, best);
            return new Result {
                Entries = entries.ToArray(), PersonalBest = best
            };
        }
        finally {
            requests.Release();
        }
    }

    // private members  ########################################################
    private static readonly SemaphoreSlim requests = new SemaphoreSlim(1, 1);
    private readonly FirebaseRestClient rest;
    private readonly PlayerNameConfig names;

    // private methods  ########################################################
    private static long ReadScore(Document document) {
        if (document?.fields?.score == null || !long.TryParse(
            document.fields.score.integerValue, NumberStyles.Integer,
            CultureInfo.InvariantCulture, out long value
        ) || value < 0) {
            throw new InvalidOperationException("Invalid leaderboard score.");
        }
        return value;
    }

    // REST wire types: public fields are required by Unity's JSON serializer.
    // Preserve them under IL2CPP even though only FromJson writes most fields.
    [Serializable]
    private sealed class NameDocument {
        public string name;
        public NameFields fields;
    }

    [Serializable]
    private sealed class NameFields {
        public StringValue displayName;
    }

    [Serializable, UnityEngine.Scripting.Preserve]
    private sealed class QueryResults {
        public QueryResult[] items;
    }

    [Serializable, UnityEngine.Scripting.Preserve]
    private sealed class QueryResult {
        public Document document;
    }

    [Serializable, UnityEngine.Scripting.Preserve]
    private sealed class Document {
        public string name;
        public Fields fields;
    }

    [Serializable, UnityEngine.Scripting.Preserve]
    private sealed class Fields {
        public StringValue displayName;
        public IntegerValue score;
    }

    [Serializable, UnityEngine.Scripting.Preserve]
    private sealed class StringValue {
        public string stringValue;
    }

    [Serializable, UnityEngine.Scripting.Preserve]
    private sealed class IntegerValue {
        public string integerValue;
    }
}
