using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ColonyHistory.Endings;

// One page of key moments per year; letters, messages and research are only counted
public static class ChronicleYears
{
    private const int RaidsPerYear = 3;
    private const string Spouse = "Spouse";

    public static List<ChronicleYear> Build(List<HistoryEntry> entries, List<EraSpan> eras, int endTick)
    {
        List<HistoryEntry> dated = entries.Where(e => e.Dated && e.tick <= endTick).OrderBy(e => e.tick).ToList();
        int first = HistoryDates.Year(dated.Count > 0 ? Math.Min(dated[0].tick, 0) : 0);
        int last = HistoryDates.Year(endTick);
        List<ChronicleYear> years = new();
        for (int year = first; year <= last; year++)
            years.Add(new ChronicleYear { year = year, label = year.ToString() });
        List<HistoryEntry>[] raids = new List<HistoryEntry>[years.Count];
        int[] arrived = new int[years.Count];
        int[] born = new int[years.Count];
        int[] died = new int[years.Count];
        int[] left = new int[years.Count];
        int[] raided = new int[years.Count];
        int[] researched = new int[years.Count];
        foreach (HistoryEntry entry in dated)
        {
            int index = HistoryDates.Year(entry.tick) - first;
            if (index < 0 || index >= years.Count)
                continue;
            switch (entry.category)
            {
                case HistoryCategory.Arrival when entry.kind == ArrivalKind.Born:
                    born[index]++;
                    break;
                case HistoryCategory.Arrival when entry.kind != ArrivalKind.Founder:
                    arrived[index]++;
                    break;
                case HistoryCategory.Death:
                    died[index]++;
                    break;
                case HistoryCategory.Departure:
                    left[index]++;
                    break;
                case HistoryCategory.Raid:
                    raided[index]++;
                    (raids[index] ??= new List<HistoryEntry>()).Add(entry);
                    continue;
                case HistoryCategory.Research:
                    researched[index]++;
                    break;
            }
            if (Priority(entry) >= 0)
                years[index].candidates.Add(entry);
        }
        for (int i = 0; i < years.Count; i++)
        {
            ChronicleYear year = years[i];
            if (raids[i] != null)
                year.candidates.AddRange(raids[i].OrderByDescending(e => e.value).ThenBy(e => e.tick).Take(RaidsPerYear));
            List<HistoryEntry> sorted = year.candidates.OrderByDescending(Priority).ThenBy(e => e.tick).ToList();
            year.candidates.Clear();
            year.candidates.AddRange(sorted);
            year.eras = ErasIn(eras, year.year);
            year.summary = Summary(arrived[i], born[i], died[i], left[i], raided[i], researched[i]);
        }
        return years;
    }

    private static int Priority(HistoryEntry entry) => entry.category switch
    {
        HistoryCategory.Ending => 100,
        HistoryCategory.Era => 90,
        HistoryCategory.Settlement => 80,
        HistoryCategory.Death => 70,
        HistoryCategory.Relationship when entry.kind == Spouse => 60,
        HistoryCategory.Departure => 50,
        HistoryCategory.Arrival => 40,
        HistoryCategory.Milestone => 30,
        HistoryCategory.Raid => 20,
        _ => -1,
    };

    private static string ErasIn(List<EraSpan> eras, int year)
    {
        List<string> labels = new();
        foreach (EraSpan era in eras)
        {
            if (HistoryDates.Year(era.start) <= year && HistoryDates.Year(era.end) >= year)
                labels.Add(era.label);
        }
        return string.Join(" – ", labels);
    }

    private static string Summary(int arrived, int born, int died, int left, int raids, int research)
    {
        List<string> parts = new();
        if (arrived > 0)
            parts.Add("ColonyHistory_Book_Arrived".Translate(arrived));
        if (born > 0)
            parts.Add("ColonyHistory_Book_Born".Translate(born));
        if (died > 0)
            parts.Add("ColonyHistory_Book_Died".Translate(died));
        if (left > 0)
            parts.Add("ColonyHistory_Book_Left".Translate(left));
        if (raids > 0)
            parts.Add(raids == 1 ? "ColonyHistory_Book_Raid".Translate().ToString() : "ColonyHistory_Book_Raids".Translate(raids).ToString());
        if (research > 0)
            parts.Add(research == 1 ? "ColonyHistory_Book_Discovery".Translate().ToString() : "ColonyHistory_Book_Discoveries".Translate(research).ToString());
        return string.Join(" · ", parts);
    }
}
