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
    public const float RosterHeadHeight = 64f;
    public const float CardWidth = 118f;
    public const float CardHeight = 170f;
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
        foreach (ChronicleYear year in snapshot.years)
            pages.Add(YearPage(year, body.y - YearHeadHeight - RowHeight));
        AddRoster(snapshot.colonists.Count, body);
        if (pages.Count % 2 == 1)
            pages.Add(new BookPage { kind = BookPageKind.End, label = "ColonyHistory_Book_End".Translate() });
        for (int i = 1; i < pages.Count; i++)
            pages[i].number = "— " + (i + 1) + " —";
        for (int i = 0; i + 1 < pages.Count; i += 2)
        {
            string left = pages[i].label;
            string right = pages[i + 1].label;
            spreadLabels.Add(left == right ? left : left + " – " + right);
        }
    }

    private static BookPage YearPage(ChronicleYear year, float room)
    {
        BookPage page = new() { kind = BookPageKind.Year, year = year, label = year.year.ToString() };
        List<HistoryEntry> chosen = new();
        HashSet<Quadrum> quadrums = new();
        float used = 0f;
        foreach (HistoryEntry entry in year.candidates)
        {
            Quadrum quadrum = HistoryDates.Quadrum(entry.tick);
            float add = RowHeight + (quadrums.Contains(quadrum) ? 0f : QuadrumHeight);
            if (used + add > room)
                continue;
            chosen.Add(entry);
            quadrums.Add(quadrum);
            used += add;
        }
        chosen.Sort((a, b) => a.tick.CompareTo(b.tick));
        Quadrum? current = null;
        foreach (HistoryEntry entry in chosen)
        {
            Quadrum quadrum = HistoryDates.Quadrum(entry.tick);
            if (current != quadrum)
            {
                current = quadrum;
                page.lines.Add(new BookLine { header = true, text = quadrum.Label().CapitalizeFirst() });
            }
            EntryText text = EntryText.Of(entry);
            page.lines.Add(new BookLine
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
        int hidden = year.candidates.Count - chosen.Count;
        if (hidden > 0)
            page.more = "ColonyHistory_Book_More".Translate(hidden);
        return page;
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
