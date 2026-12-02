using System;
using System.Globalization;
using Playledger;
using UnityEngine;

/// <summary>
/// What the analytics report of this game shows, declared through the
/// playledger package: its headings, facts, charts and tables. The report
/// generator lays them out, so no markdown is written here.
/// </summary>
public static class MonkobraReport {
    // Public Methods  #########################################################
    /// <returns>declaration saved along every session</returns>
    public static ReportSpec BuildSpec() {
        ReportSpec spec = new ReportSpec("MonKobra Analytics");
        DeclareSummary(spec.Summary);
        DeclareRun(spec.Run);

        return spec;
    }

    /// <returns>the recorded session as playledger saves it, w/ the numbers
    /// and texts only this game can compose</returns>
    /// <param name="data">what <see cref="AnalyticsManager"/> collected</param>
    /// <param name="now">moment a run still open ends at</param>
    public static Session BuildSession(SessionData data, DateTime now) {
        Session session = new Session(
            data.Title,
            "MonKobra v" + data.AppVersion
        );
        session.DefineSeries(SAMPLES, HEIGHT, STAMINA);
        foreach (RunData run in data.Runs) {
            FillRun(session.AddRun(), run, now);
        }

        return session;
    }

    // constants  ##############################################################
    // field & series names shared by the declaration and the data
    private const string MODE = "mode";
    private const string STATUS = "status";
    private const string HIGHEST_HEIGHT = "highestHeight";
    private const string DEATH_HEIGHT = "deathHeight";
    private const string DEATH_CAUSE = "deathCause";
    private const string DURATION = "duration";
    private const string TIME_START = "timeStart";
    private const string TIME_STOP = "timeStop";
    private const string ZONE_EXIT = "zoneExit";
    private const string HEIGHT_MIN = "heightMin";
    private const string HEIGHT_MAX = "heightMax";
    private const string STAMINA_MAX = "staminaMax";
    private const string SCORE = "score";
    private const string HEIGHT_SCORE = "heightScore";
    private const string SAMPLES = "samples";
    private const string HEIGHT = "height";
    private const string STAMINA = "stamina";

    // private methods  ########################################################
    // sums up the lost runs, split by mode as their difficulty differs
    private static void DeclareSummary(SummarySpec summary) {
        DeathCause[] causes = (DeathCause[])Enum.GetValues(typeof(DeathCause));
        string[] causeOrder = Array.ConvertAll(
            causes,
            DeathCauseResolver.GetDisplayName
        );
        summary.Only(STATUS, RunStatus.Lost.ToString())
            .SplitBy(MODE, Enum.GetNames(typeof(RunMode)))
            .CountPie("Death Causes", DEATH_CAUSE, causeOrder)
            .RunBars("Final Score vs Run", SCORE, "Score")
            .RunBars("Highest Height vs Run", HIGHEST_HEIGHT, "Height (u)")
            .RunBars("Death Height vs Run", DEATH_HEIGHT, "Height (u)")
            .RunBars("Duration vs Run", DURATION, "Duration (s)");
    }

    // blocks of every run, in report order
    private static void DeclareRun(RunSpec run) {
        string lost = RunStatus.Lost.ToString();
        run.Fact("Mode", MODE)
            .Fact("Status", STATUS, Format.Text, When.NotEquals(STATUS, lost))
            .Fact("Highest Height", HIGHEST_HEIGHT, Format.Signed1)
            .Fact(
                "Death Height",
                DEATH_HEIGHT,
                Format.Signed1,
                When.Equals(STATUS, lost)
            )
            .Fact(
                "Death Cause",
                DEATH_CAUSE,
                Format.Text,
                When.Equals(STATUS, lost)
            );

        run.Heading("Run Duration", DURATION, Format.Fixed1, " s")
            .Fact("Time Start", TIME_START)
            .Fact("Time Stop", TIME_STOP)
            .Fact("Starting Zone Exit", ZONE_EXIT)
            .LineChart(
                "Height vs Time",
                series: SAMPLES,
                y: HEIGHT,
                yLabel: "Height (u)",
                min: HEIGHT_MIN,
                max: HEIGHT_MAX
            );

        DeclareScore(run);

        // every metric gets one table, a new metric needs no code here
        foreach (AnalyticsMetric metric in AnalyticsMetrics.All) {
            string[] columns = AnalyticsMetrics.HasHeight(metric)
                ? new[] { "y" }
                : Array.Empty<string>();
            run.EventTable(
                metric.ToString(),
                AnalyticsMetrics.GetTitle(metric),
                columns
            );
            // stamina is refilled by bananas, so its curve sits under them
            if (metric == AnalyticsMetric.Banana) {
                run.LineChart(
                    "Stamina vs Time",
                    series: SAMPLES,
                    y: STAMINA,
                    yLabel: "Stamina",
                    min: 0,
                    max: STAMINA_MAX
                );
            }
        }
    }

    // the score, a line per source, then the pie of those sources
    private static void DeclareScore(RunSpec run) {
        RewardKind[] kinds = (RewardKind[])Enum.GetValues(typeof(RewardKind));
        run.Heading("Final Score", SCORE)
            .Fact("Score from Height", HEIGHT_SCORE);
        var slices = new (string label, string field)[kinds.Length + 1];
        slices[0] = ("Height", HEIGHT_SCORE);
        for (int i = 0; i < kinds.Length; i++) {
            string label = GetRewardLabel(kinds[i]);
            run.Fact("Score from " + label, GetScoreTextField(kinds[i]));
            slices[i + 1] = (label, GetScoreField(kinds[i]));
        }
        run.PieOfFields("Score Split", slices);
    }

    // every value the declared blocks read
    private static void FillRun(Run run, RunData data, DateTime now) {
        // a run still open ends at this very moment
        bool isOpen = data.Status == RunStatus.InProgress;
        EventStamp end = isOpen
            ? new EventStamp(now, data.End.Height)
            : data.End;
        float duration = isOpen
            ? (float)(end.Clock - data.StartClock).TotalSeconds
            : data.DurationS;

        run.Set(MODE, data.Mode.ToString());
        run.Set(STATUS, data.Status.ToString());
        run.Set(HIGHEST_HEIGHT, data.HighestHeight);
        run.Set(DEATH_HEIGHT, end.Height);
        if (data.Status == RunStatus.Lost) {
            run.Set(
                DEATH_CAUSE,
                DeathCauseResolver.GetDisplayName(data.Cause)
            );
        }
        run.Set(DURATION, duration);
        run.Set(TIME_START, FormatClock(data.StartClock));
        run.Set(TIME_STOP, FormatClock(end.Clock));
        if (data.HasZoneExit) {
            run.Set(
                ZONE_EXIT,
                "+" + (data.ZoneExit.Clock - data.StartClock).ToString(
                    @"hh\:mm\:ss",
                    CultureInfo.InvariantCulture
                ) + ", y " + data.ZoneExit.Height.ToString(
                    "+0.0;-0.0;+0.0",
                    CultureInfo.InvariantCulture
                )
            );
        }

        FillScore(run, data);
        FillSamples(run, data);
        foreach (AnalyticsMetric metric in AnalyticsMetrics.All) {
            foreach (EventStamp stamp in data.GetEvents(metric)) {
                run.Event(
                    metric.ToString(),
                    (stamp.Clock - data.StartClock).TotalSeconds,
                    stamp.Height
                );
            }
        }
    }

    private static void FillScore(Run run, RunData data) {
        run.Set(SCORE, data.TotalScore);
        run.Set(HEIGHT_SCORE, data.HeightScore);
        // banana and coconut always show, the other kinds only once scored
        foreach (RewardKind kind in Enum.GetValues(typeof(RewardKind))) {
            long score = data.RewardScoreByKind[(int)kind];
            run.Set(GetScoreField(kind), score);
            bool isFruit = kind == RewardKind.Banana
                || kind == RewardKind.Coconut;
            if (score <= 0 && !isFruit) {
                continue;
            }
            AnalyticsMetric? counter = GetCountMetric(kind);
            run.Set(
                GetScoreTextField(kind),
                FormatPickupScore(
                    score,
                    counter.HasValue ? data.CountOf(counter.Value) : 0
                )
            );
        }
    }

    // the samples, and the ranges of the 2 charts drawn from them
    private static void FillSamples(Run run, RunData data) {
        float minHeight = 0f;
        float maxHeight = 1f;
        foreach (RunSample sample in data.Samples) {
            // rounded as a float, a widened one can round the other way
            double elapsedS = double.Parse(
                sample.Elapsed.ToString("F1", CultureInfo.InvariantCulture),
                CultureInfo.InvariantCulture
            );
            run.Sample(SAMPLES, elapsedS, sample.Height, sample.Stamina);
            minHeight = Mathf.Min(minHeight, sample.Height);
            maxHeight = Mathf.Max(maxHeight, sample.Height);
        }

        run.Set(HEIGHT_MIN, Mathf.FloorToInt(minHeight));
        run.Set(HEIGHT_MAX, Mathf.CeilToInt(maxHeight));
        run.Set(STAMINA_MAX, Mathf.Max(1, Mathf.CeilToInt(data.MaxStamina)));
    }

    private static string FormatClock(DateTime clock) {
        return clock.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
    }

    // "unit * count = total" when every pickup of the kind paid the same, else
    // total only
    private static string FormatPickupScore(long total, int count) {
        if (count > 0 && total % count == 0) {
            return (total / count) + " * " + count + " = " + total;
        }

        return total.ToString(CultureInfo.InvariantCulture);
    }

    // the metric whose count equals how often a kind scored, none when no
    // metric matches (a cobra freeze also counts the boss armor's freezes)
    private static AnalyticsMetric? GetCountMetric(RewardKind kind) {
        switch (kind) {
            case RewardKind.Banana:
                return AnalyticsMetric.Banana;
            case RewardKind.Coconut:
                return AnalyticsMetric.Coconut;
            case RewardKind.Pineapple:
                return AnalyticsMetric.PineappleLeap;
            case RewardKind.HeightMarker:
                return AnalyticsMetric.HeightMarker;
            case RewardKind.WebEscape:
                return AnalyticsMetric.WebEscape;
            case RewardKind.SpiderKingDefeat:
                return AnalyticsMetric.SpiderWin;
            default:
                return null;
        }
    }

    // field holding the points of a kind, for the pie
    private static string GetScoreField(RewardKind kind) {
        return "score" + kind;
    }

    // field holding the line of a kind, absent when the report hides it
    private static string GetScoreTextField(RewardKind kind) {
        return "scoreText" + kind;
    }

    // how the report words a reward kind
    private static string GetRewardLabel(RewardKind kind) {
        switch (kind) {
            case RewardKind.CobraFreeze:
                return "Cobra Freeze";
            case RewardKind.HeightMarker:
                return "Height Marker";
            case RewardKind.WebEscape:
                return "Web Escape";
            case RewardKind.CobraKingDefeat:
                return "Cobra King Defeat";
            case RewardKind.SpiderKingDefeat:
                return "Spider King Defeat";
            case RewardKind.CrownHit:
                return "Crown Hit";
            case RewardKind.SpiderHit:
                return "Spider Hit";
            case RewardKind.TailParry:
                return "Tail Parry";
            case RewardKind.DashDodge:
                return "Dash Dodge";
            default:
                return kind.ToString();
        }
    }
}
