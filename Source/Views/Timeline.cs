using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyHistory.Views;

// The rows of a timeline: entries in date order under year and quadrum headings, undated entries last
public static class Timeline
{
    public static void Build(List<HistoryEntry> entries, TimelineFilter filter, List<EraSpan> eras, List<TimelineRow> rows, int[] counts)
    {
        rows.Clear();
        for (int i = 0; i < counts.Length; i++)
            counts[i] = 0;
        List<HistoryEntry> shown = new();
        List<HistoryEntry> undated = new();
        string needle = filter.search.Trim().ToLowerInvariant();
        for (int i = 0; i < entries.Count; i++)
        {
            HistoryEntry entry = entries[i];
            EntryText text = EntryText.Of(entry);
            if (!filter.Shows(entry, text, needle))
                continue;
            counts[(int)entry.category]++;
            (entry.Dated ? shown : undated).Add(entry);
        }
        // OrderBy is stable, so entries recorded in the same tick keep their order
        List<HistoryEntry> sorted = filter.newestFirst ? shown.OrderByDescending(e => e.tick).ToList() : shown.OrderBy(e => e.tick).ToList();
        int lastYear = int.MinValue;
        Quadrum lastQuadrum = Quadrum.Undefined;
        for (int i = 0; i < sorted.Count; i++)
        {
            HistoryEntry entry = sorted[i];
            int year = HistoryDates.Year(entry.tick);
            Quadrum quadrum = HistoryDates.Quadrum(entry.tick);
            if (year != lastYear || quadrum != lastQuadrum)
            {
                lastYear = year;
                lastQuadrum = quadrum;
                rows.Add(new TimelineRow { header = "ColonyHistory_QuadrumHeader".Translate(quadrum.Label(), year) });
            }
            rows.Add(new TimelineRow { entry = entry, era = EraAt(eras, entry.tick) });
        }
        if (undated.Count > 0)
        {
            rows.Add(new TimelineRow { header = "ColonyHistory_Undated".Translate() });
            for (int i = 0; i < undated.Count; i++)
                rows.Add(new TimelineRow { entry = undated[i] });
        }
    }

    public static EraSpan? EraAt(List<EraSpan> eras, int tick)
    {
        for (int i = eras.Count - 1; i >= 0; i--)
        {
            if (tick >= eras[i].start)
                return eras[i];
        }
        return eras.Count > 0 ? eras[0] : null;
    }
}
