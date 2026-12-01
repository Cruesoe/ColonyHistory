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
    public string finalWealth = "";
    public Ideo? ideo;
    public string ideoName = "";
    public string ideoMemes = "";
    public Texture2D? ideoIcon;
    public Color ideoColor = Color.white;
    public readonly List<EndingStat> stats = new();
    public List<EraSpan> eras = new();
    public readonly List<string> eraDays = new();
    public List<ChronicleYear> years = new();
    public List<EndingColonist> colonists = new();

    public static EndingSnapshot GameOver(ChoiceLetter? letter, bool preview)
    {
        EndingSnapshot snapshot = Begin(EndingKind.ColonyLost, false, preview);
        snapshot.subtitle = letter != null && !letter.Text.NullOrEmpty() ? letter.Text.Resolve()
            : preview ? ""
            : "ColonyHistory_EveryoneGone".Translate().ToString();
        return snapshot.Finish();
    }

    public static EndingSnapshot Won(string kind, PendingCredits? credits, bool preview)
    {
        EndingSnapshot snapshot = Begin(kind, true, preview);
        string? intro = credits?.victoryText?.Split('\n').FirstOrDefault(line => !line.Trim().NullOrEmpty());
        snapshot.subtitle = !intro.NullOrEmpty() ? intro!.Trim() : "";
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
        AddIdeo();
        return this;
    }

    private void AddIdeo()
    {
        Ideo? ideo = ModsConfig.IdeologyActive ? Faction.OfPlayerSilentFail?.ideos?.PrimaryIdeo : null;
        if (ideo == null)
            return;
        this.ideo = ideo;
        ideoName = ideo.name ?? "";
        ideoIcon = ideo.Icon;
        ideoColor = ideo.Color;
        ideoMemes = string.Join(" · ", ideo.memes.Select(meme => meme.LabelCap.ToString()));
    }

    private void AddStats(List<HistoryEntry> entries, ColonyHistoryRecord? record)
    {
        StatsRecord vanilla = Find.StoryWatcher.statsRecord;
        List<HistoryEntry> Of(HistoryCategory category) => entries.Where(e => e.category == category).ToList();

        float wealth = ColonyHistoryRecord.ColonyWealth();
        float peak = Math.Max(wealth, record?.PeakWealth ?? 0f);
        finalWealth = wealth.ToStringMoney();
        List<HistoryEntry> raids = Of(HistoryCategory.Raid);
        List<HistoryEntry> deaths = Of(HistoryCategory.Death);
        List<HistoryEntry> research = Of(HistoryCategory.Research);
        List<HistoryEntry> settlements = Of(HistoryCategory.Settlement);
        Stat(HistoryLooks.CalendarTex, "ColonyHistory_Stat_Lasted", HistoryDates.Period(tick));
        Stat(HistoryLooks.WealthTex, "ColonyHistory_Stat_Wealth", peak > wealth + 1f
            ? "ColonyHistory_WealthWithPeak".Translate(wealth.ToStringMoney(), peak.ToStringMoney()).ToString()
            : wealth.ToStringMoney(), entries.Where(e => e.category == HistoryCategory.Milestone && e.kind == MilestoneKind.Wealth).ToList());
        List<StatPerson> peakPeople = PeakMembers(entries, out int peakTick);
        int peakCount = peakPeople.Count > 0 ? peakPeople.Count : Math.Max(record?.PeakPopulation ?? 0, ColonyHistoryRecord.Population());
        EndingStat largest = Stat(HistoryLooks.ColonistsTex, "ColonyHistory_Stat_PeakColonists", peakCount.ToString());
        if (peakPeople.Count > 0)
        {
            largest.people = peakPeople;
            largest.listTitle = "ColonyHistory_Stat_PeakColonistsList".Translate(peakCount, HistoryDates.Full(peakTick));
        }
        Stat(HistoryLooks.Icon(HistoryCategory.Raid), "ColonyHistory_Stat_Raids", Math.Max(raids.Count, vanilla.numRaidsEnemy).ToString(), raids);
        Stat(HistoryLooks.Icon(HistoryCategory.Death), "ColonyHistory_Stat_Deaths", Math.Max(deaths.Count, vanilla.colonistsKilled).ToString(), deaths);
        Stat(HistoryLooks.Icon(HistoryCategory.Research), "ColonyHistory_Stat_Research", research.Count.ToString(), research);
        Stat(HistoryLooks.Icon(HistoryCategory.Settlement), "ColonyHistory_Stat_Settlements", settlements.Count(e => e.kind is SettlementKind.Founded or SettlementKind.Settled).ToString(), settlements);
    }

    private EndingStat Stat(Texture2D? icon, string key, string value, List<HistoryEntry>? list = null)
    {
        EndingStat stat = new() { icon = icon, label = key.Translate(), value = value, tip = (key + "Tip").Translate() };
        if (list != null && list.Count > 0)
        {
            stat.entries = list;
            stat.listTitle = stat.label;
        }
        stats.Add(stat);
        return stat;
    }

    // Who was in the colony when the record counts the most colonists at once; slaves are left out
    private List<StatPerson> PeakMembers(List<HistoryEntry> entries, out int peakTick)
    {
        HashSet<string> slaves = new(colonists.Where(c => c.pawn.IsSlave).Select(c => c.pawn.ThingID));
        HashSet<string> now = new();
        HashSet<string> best = new();
        Dictionary<string, string> names = new();
        peakTick = 0;
        foreach (HistoryEntry entry in entries.Where(e => e.pawnIds.Count > 0).OrderBy(e => e.tick))
        {
            string id = entry.pawnIds[0];
            if (entry.pawnNames.Count > 0)
                names[id] = entry.pawnNames[0];
            if (entry.category == HistoryCategory.Arrival && !slaves.Contains(id))
            {
                now.Add(id);
                if (now.Count > best.Count)
                {
                    best = new HashSet<string>(now);
                    peakTick = Math.Max(entry.tick, 0);
                }
            }
            else if (entry.category is HistoryCategory.Death or HistoryCategory.Departure)
            {
                now.Remove(id);
            }
        }
        List<StatPerson> people = new();
        foreach (string id in best)
        {
            EndingColonist? colonist = colonists.FirstOrDefault(c => c.pawn.ThingID == id);
            people.Add(new StatPerson
            {
                name = colonist?.name ?? (names.TryGetValue(id, out string? name) ? name! : id),
                status = colonist?.status ?? "",
                colonist = colonist,
            });
        }
        people.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.CurrentCulture));
        return people;
    }
}
