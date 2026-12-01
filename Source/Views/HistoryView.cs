using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyHistory.Views;

// The History tab's filters and rows. Filters last for the game; rows are rebuilt when the record, the filters or the day change.
public static class HistoryView
{
    public static readonly TimelineFilter filter = new();
    public static readonly List<TimelineRow> rows = new();
    public static readonly int[] shownCounts = new int[HistoryLooks.Categories.Length];
    public static readonly int[] totals = new int[HistoryLooks.Categories.Length];
    public static readonly string[] totalTexts = Zeros();
    public static readonly List<EraSpan> eras = new();
    public static readonly List<string> eraDays = new();
    public static readonly List<ColonistChoice> colonists = new();
    public static readonly List<Stat> stats = new();
    public static int version;
    public static int shownCount;

    private static Game? game;
    private static int builtCount = -1;
    private static int builtDay = -1;
    private static bool dirty = true;

    public static void SetDirty() => dirty = true;

    private static string[] Zeros()
    {
        string[] texts = new string[HistoryLooks.Categories.Length];
        for (int i = 0; i < texts.Length; i++)
            texts[i] = "0";
        return texts;
    }

    public static void Clear()
    {
        game = null;
        rows.Clear();
        eras.Clear();
        eraDays.Clear();
        colonists.Clear();
        stats.Clear();
        filter.era = null;
        builtCount = -1;
        builtDay = -1;
        dirty = true;
    }

    public static void Refresh()
    {
        ColonyHistoryRecord? record = ColonyHistoryRecord.Instance;
        if (record == null)
            return;
        if (game != Current.Game)
        {
            game = Current.Game;
            filter.hidden.Clear();
            filter.pawnId = null;
            filter.pawnName = "";
            filter.era = null;
            filter.search = "";
            dirty = true;
        }
        List<HistoryEntry> entries = record.EntriesForReading;
        int day = GenDate.DaysPassed;
        if (!dirty && builtCount == entries.Count && builtDay == day)
            return;
        bool recordChanged = builtCount != entries.Count || builtDay != day;
        dirty = false;
        builtCount = entries.Count;
        builtDay = day;
        if (recordChanged)
            RebuildRecordData(entries);
        Timeline.Build(entries, filter, eras, rows, shownCounts);
        shownCount = 0;
        for (int i = 0; i < shownCounts.Length; i++)
            shownCount += shownCounts[i];
        RebuildStats();
        version++;
    }

    private static void RebuildRecordData(List<HistoryEntry> entries)
    {
        for (int i = 0; i < totals.Length; i++)
            totals[i] = 0;
        // Letters name raiders and visitors too; only pawns with an arrival or death entry are offered
        Dictionary<string, ColonistChoice> byId = new();
        for (int i = 0; i < entries.Count; i++)
        {
            HistoryEntry entry = entries[i];
            totals[(int)entry.category]++;
            if (entry.category is HistoryCategory.Arrival or HistoryCategory.Death && entry.pawnIds.Count > 0 && entry.pawnNames.Count > 0 && !byId.ContainsKey(entry.pawnIds[0]))
                byId[entry.pawnIds[0]] = new ColonistChoice { id = entry.pawnIds[0], name = entry.pawnNames[0] };
        }
        for (int i = 0; i < entries.Count; i++)
        {
            List<string> ids = entries[i].pawnIds;
            for (int p = 0; p < ids.Count; p++)
            {
                if (byId.TryGetValue(ids[p], out ColonistChoice? choice))
                    choice.count++;
            }
        }
        for (int i = 0; i < totals.Length; i++)
            totalTexts[i] = totals[i].ToString();
        colonists.Clear();
        colonists.AddRange(byId.Values.OrderBy(c => c.name));
        string? eraLabel = filter.era?.label;
        eras.Clear();
        eras.AddRange(EraSpans.From(entries, Find.TickManager.TicksGame));
        eraDays.Clear();
        for (int i = 0; i < eras.Count; i++)
            eraDays.Add(HistoryDates.Period(eras[i].Ticks));
        // The selected era keeps its place when the spans are rebuilt
        filter.era = eraLabel == null ? null : eras.FirstOrDefault(e => e.label == eraLabel);
    }

    private static void RebuildStats()
    {
        stats.Clear();
        stats.Add(new Stat("scroll", shownCount, Skin.Current.Gray, "ColonyHistory_Stat_Entries".Translate(), "ColonyHistory_Stat_EntriesTip".Translate()));
        AddStat(HistoryCategory.Arrival);
        AddStat(HistoryCategory.Death);
        AddStat(HistoryCategory.Raid);
        AddStat(HistoryCategory.Research);
    }

    private static void AddStat(HistoryCategory category)
    {
        int count = shownCounts[(int)category];
        stats.Add(new Stat(HistoryLooks.IconNames[(int)category], count, HistoryLooks.Color(category), HistoryLooks.Label(category), HistoryLooks.Tip(category)));
    }
}
