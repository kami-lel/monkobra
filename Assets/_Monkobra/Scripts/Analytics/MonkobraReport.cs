using System;
using Playledger;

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
