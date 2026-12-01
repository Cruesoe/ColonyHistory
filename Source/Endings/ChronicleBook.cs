using System.Collections.Generic;
using ColonyHistory.Views;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyHistory.Endings;

// Lays the chronicle out into pages for one page size; laid out again only when the size changes
public class ChronicleBook
{
    public const float RowHeight = 26f;
    public const float QuadrumHeight = 34f;
    public const float YearHeadHeight = 128f;
    public const float YearGap = 30f;
    public const float QuietHeight = 40f;
    public const float RosterHeadHeight = 64f;
    public const float CardWidth = 118f;
    public const float CardHeight = 190f;
    public const float CardGap = 10f;

    public readonly List<BookPage> pages = new();
    public readonly List<string> spreadLabels = new();
    private Vector2 laidOutFor = new(-1f, -1f);

    public int Spreads => pages.Count / 2;

    public void Layout(EndingSnapshot snapshot, Vector2 body)
    {
        if (laidOutFor == body && pages.Count > 0)
            return;
        laidOutFor = body;
        pages.Clear();
        spreadLabels.Clear();
        pages.Add(new BookPage { kind = BookPageKind.Title, label = "ColonyHistory_Book_TitlePage".Translate() });
        pages.Add(new BookPage { kind = BookPageKind.Colony, label = "ColonyHistory_Book_ColonyPage".Translate() });
        AddYears(snapshot.years, body.y);
        AddRoster(snapshot.colonists.Count, body);
        if (pages.Count % 2 == 1)
            pages.Add(new BookPage { kind = BookPageKind.End, label = "ColonyHistory_Book_End".Translate() });
        for (int i = 1; i < pages.Count; i++)
            pages[i].number = "— " + (i + 1) + " —";
        for (int i = 0; i + 1 < pages.Count; i += 2)
        {
            string first = First(pages[i]);
            string last = Last(pages[i + 1]);
            spreadLabels.Add(first == last ? first : first + " – " + last);
        }
    }

    private static string First(BookPage page) => page.years.Count > 0 ? page.years[0].year.year.ToString() : page.label;

    private static string Last(BookPage page) => page.years.Count > 0 ? page.years[page.years.Count - 1].year.year.ToString() : page.label;

    // Whole years share a page while they fit; a year too long for a page of its own keeps its most important moments
    private void AddYears(List<ChronicleYear> years, float room)
    {
        BookPage? page = null;
        float used = 0f;
        foreach (ChronicleYear year in years)
        {
            YearBlock whole = Block(year, float.MaxValue);
            if (page != null && used + YearGap + whole.height <= room)
            {
                page.years.Add(whole);
                used += YearGap + whole.height;
                continue;
            }
            YearBlock block = whole.height <= room ? whole : Block(year, room);
            page = new BookPage { kind = BookPageKind.Year };
            page.years.Add(block);
            pages.Add(page);
            used = block.height;
        }
        foreach (BookPage each in pages)
        {
            if (each.kind != BookPageKind.Year)
                continue;
            string first = First(each);
            string last = Last(each);
            each.label = first == last ? first : first + " – " + last;
        }
    }

    private static float LinesHeight(List<HistoryEntry> entries)
    {
        HashSet<Quadrum> quadrums = new();
        foreach (HistoryEntry entry in entries)
            quadrums.Add(HistoryDates.Quadrum(entry.tick));
        return entries.Count * RowHeight + quadrums.Count * QuadrumHeight;
    }

    private static YearBlock Block(ChronicleYear year, float room)
    {
        YearBlock block = new() { year = year };
        List<HistoryEntry> chosen = new();
        float whole = YearHeadHeight + (year.candidates.Count == 0 ? QuietHeight : LinesHeight(year.candidates));
        if (whole <= room)
        {
            chosen.AddRange(year.candidates);
            block.height = whole;
        }
        else
        {
            float space = room - YearHeadHeight - RowHeight;
            HashSet<Quadrum> quadrums = new();
            float used = 0f;
            foreach (HistoryEntry entry in year.candidates)
            {
                Quadrum quadrum = HistoryDates.Quadrum(entry.tick);
                float add = RowHeight + (quadrums.Contains(quadrum) ? 0f : QuadrumHeight);
                if (used + add > space)
                    continue;
                chosen.Add(entry);
                quadrums.Add(quadrum);
                used += add;
            }
            block.more = "ColonyHistory_Book_More".Translate(year.candidates.Count - chosen.Count);
            block.height = room;
        }
        chosen.Sort((a, b) => a.tick.CompareTo(b.tick));
        Quadrum? current = null;
        foreach (HistoryEntry entry in chosen)
        {
            Quadrum quadrum = HistoryDates.Quadrum(entry.tick);
            if (current != quadrum)
            {
                current = quadrum;
                block.lines.Add(new BookLine { header = true, text = quadrum.Label().CapitalizeFirst() });
            }
            EntryText text = EntryText.Of(entry);
            block.lines.Add(new BookLine
            {
                text = text.text,
                day = text.day,
                tip = text.tipBody,
                entry = entry,
                ink = entry.category switch
                {
                    HistoryCategory.Death => BookInk.InkRed,
                    HistoryCategory.Ending or HistoryCategory.Era => BookInk.InkGold,
                    _ => BookInk.Ink,
                },
                mark = BookInk.OnPaper(HistoryLooks.Color(entry.category)),
            });
        }
        return block;
    }

    private void AddRoster(int count, Vector2 body)
    {
        if (count == 0)
            return;
        int columns = Mathf.Max(1, Mathf.FloorToInt((body.x + CardGap) / (CardWidth + CardGap)));
        int rows = Mathf.Max(1, Mathf.FloorToInt((body.y - RosterHeadHeight + CardGap) / (CardHeight + CardGap)));
        int perPage = columns * rows;
        string label = "ColonyHistory_Book_RosterPage".Translate();
        for (int start = 0; start < count; start += perPage)
            pages.Add(new BookPage { kind = BookPageKind.Roster, label = label, rosterStart = start, rosterCount = Mathf.Min(perPage, count - start) });
    }
}
