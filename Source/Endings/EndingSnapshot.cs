using System;
using System.Collections.Generic;
using System.Linq;
using ColonyHistory.Views;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyHistory.Endings;

public class EndingSnapshot
{
    public bool victory;
    public bool preview;
    public string kind = "";
    public string kicker = "";
    public string heading = "";
    public string colonyName = "";
    public string subtitle = "";
    public string lasted = "";
    public string span = "";
    public int tick;
    public VictoryScore? score;
    public readonly List<EndingStat> stats = new();
    public List<EraSpan> eras = new();
    public readonly List<string> eraDays = new();
    public List<ChronicleYear> years = new();
    public List<EndingColonist> colonists = new();

    public static EndingSnapshot GameOver(ChoiceLetter? letter, bool preview)
    {
        EndingSnapshot snapshot = Begin(EndingKind.ColonyLost, false, preview);
        snapshot.subtitle = letter != null && !letter.Text.NullOrEmpty() ? letter.Text.Resolve()
            : preview ? "ColonyHistory_PreviewSubtitle".Translate().ToString()
            : "ColonyHistory_EveryoneGone".Translate().ToString();
        return snapshot.Finish();
    }

    public static EndingSnapshot Won(string kind, PendingCredits? credits, bool preview)
    {
        EndingSnapshot snapshot = Begin(kind, true, preview);
        string? intro = credits?.victoryText?.Split('\n').FirstOrDefault(line => !line.Trim().NullOrEmpty());
        snapshot.subtitle = !intro.NullOrEmpty() ? intro!.Trim()
            : preview ? "ColonyHistory_PreviewSubtitle".Translate().ToString()
            : "";
        ColonyHistoryRecord? record = ColonyHistoryRecord.Instance;
        snapshot.score = preview && record != null ? VictoryScore.Compute(kind, 0, record) : record?.Victory;
        return snapshot.Finish();
    }

    private static EndingSnapshot Begin(string kind, bool victory, bool preview)
    {
        int tick = Find.TickManager.TicksGame;
        string period = HistoryDates.Period(tick);
        return new EndingSnapshot
        {
            kind = kind,
            victory = victory,
            preview = preview,
            tick = tick,
            kicker = (victory ? "ColonyHistory_Card_Victory" : "ColonyHistory_Card_GameOver").Translate().ToString().ToUpper(),
            heading = ("ColonyHistory_Heading_" + kind).Translate(),
            colonyName = Faction.OfPlayerSilentFail?.Name.NullOrEmpty() == false ? Faction.OfPlayer.Name : "ColonyHistory_UnnamedColony".Translate().ToString(),
            lasted = "ColonyHistory_Lasted".Translate(period, HistoryDates.Full(tick)),
        };
    }

    private EndingSnapshot Finish()
    {
        colonists = EndingRoster.Gather(victory, preview);
        ColonyHistoryRecord? record = ColonyHistoryRecord.Instance;
        List<HistoryEntry> entries = record?.EntriesForReading ?? new List<HistoryEntry>();
        eras = EraSpans.From(entries, tick);
        for (int i = 0; i < eras.Count; i++)
            eraDays.Add(HistoryDates.Period(eras[i].Ticks));
        AddStats(entries, record);
        years = ChronicleYears.Build(entries, eras, tick);
        int first = years.Count > 0 ? years[0].year : HistoryDates.Year(tick);
        int last = HistoryDates.Year(tick);
        span = first == last ? last.ToString() : first + " – " + last;
        return this;
    }

    private void AddStats(List<HistoryEntry> entries, ColonyHistoryRecord? record)
    {
        StatsRecord vanilla = Find.StoryWatcher.statsRecord;
        int Count(HistoryCategory category) => entries.Count(e => e.category == category);

        float wealth = ColonyHistoryRecord.ColonyWealth();
        float peak = Math.Max(wealth, record?.PeakWealth ?? 0f);
        Stat(HistoryLooks.CalendarTex, "ColonyHistory_Stat_Lasted", HistoryDates.Period(tick));
        Stat(HistoryLooks.WealthTex, "ColonyHistory_Stat_Wealth", peak > wealth + 1f
            ? "ColonyHistory_WealthWithPeak".Translate(wealth.ToStringMoney(), peak.ToStringMoney()).ToString()
            : wealth.ToStringMoney());
        Stat(HistoryLooks.ColonistsTex, "ColonyHistory_Stat_PeakColonists", Math.Max(record?.PeakPopulation ?? 0, vanilla.greatestPopulation).ToString());
        Stat(HistoryLooks.Icon(HistoryCategory.Raid), "ColonyHistory_Stat_Raids", Math.Max(Count(HistoryCategory.Raid), vanilla.numRaidsEnemy).ToString());
        Stat(HistoryLooks.Icon(HistoryCategory.Death), "ColonyHistory_Stat_Deaths", Math.Max(Count(HistoryCategory.Death), vanilla.colonistsKilled).ToString());
        Stat(HistoryLooks.Icon(HistoryCategory.Research), "ColonyHistory_Stat_Research", Count(HistoryCategory.Research).ToString());
        Stat(HistoryLooks.Icon(HistoryCategory.Settlement), "ColonyHistory_Stat_Settlements", entries.Count(e => e.category == HistoryCategory.Settlement && e.kind is SettlementKind.Founded or SettlementKind.Settled).ToString());
    }

    private void Stat(Texture2D? icon, string key, string value)
    {
        stats.Add(new EndingStat { icon = icon, label = key.Translate(), value = value, tip = (key + "Tip").Translate() });
    }
}
