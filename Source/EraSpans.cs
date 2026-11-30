using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ColonyHistory;

public static class EraSpans
{
    // Each dated era runs until the next one, the last until now
    public static List<EraSpan> From(List<HistoryEntry> entries, int now)
    {
        List<HistoryEntry> eras = new();
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].category == HistoryCategory.Era && entries[i].Dated)
                eras.Add(entries[i]);
        }
        eras.Sort((a, b) => a.tick.CompareTo(b.tick));
        List<EraSpan> spans = new();
        for (int i = 0; i < eras.Count; i++)
        {
            if (!Enum.TryParse(eras[i].kind, out TechLevel level))
                continue;
            if (spans.Count > 0 && spans[spans.Count - 1].level == level)
                continue;
            spans.Add(new EraSpan { level = level, label = eras[i].label ?? level.ToStringHuman().CapitalizeFirst(), start = eras[i].tick });
        }
        if (spans.Count == 0)
        {
            TechLevel level = Faction.OfPlayerSilentFail?.def.techLevel ?? TechLevel.Undefined;
            spans.Add(new EraSpan { level = level, label = level.ToStringHuman().CapitalizeFirst(), start = 0 });
        }
        for (int i = 0; i < spans.Count; i++)
            spans[i].end = i + 1 < spans.Count ? spans[i + 1].start : now;
        spans[spans.Count - 1].current = true;
        return spans;
    }
}
