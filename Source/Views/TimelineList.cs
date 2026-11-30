using System.Collections.Generic;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace ColonyHistory.Views;

// Draws only the rows in view; every row is one step high
public class TimelineList
{
    public const float RowHeight = 28f;
    public const float Step = 30f;
    private const float BandWidth = 4f;
    private const float DayWidth = 44f;
    private const float IconSize = 18f;

    private readonly bool inPlay;
    private Vector2 scroll;

    public TimelineList(bool inPlay)
    {
        this.inPlay = inPlay;
    }

    public void ToTop() => scroll = Vector2.zero;

    public void Draw(Rect rect, List<TimelineRow> rows, string emptyText)
    {
        if (rows.Count == 0)
        {
            CoreWidgets.Empty(rect, emptyText);
            return;
        }
        Rect view = Theme.BeginScroll(rect, ref scroll, rows.Count * Step);
        int first = Mathf.Max(0, Mathf.FloorToInt(scroll.y / Step));
        int last = Mathf.Min(rows.Count - 1, Mathf.CeilToInt((scroll.y + rect.height) / Step));
        for (int i = first; i <= last; i++)
        {
            Rect row = new(view.x, i * Step, view.width, RowHeight);
            if (rows[i].entry == null)
                DrawHeader(row, rows[i].header);
            else
                DrawEntry(row, rows[i], i % 2 == 1);
        }
        Theme.EndScroll();
    }

    private static void DrawHeader(Rect rect, string header)
    {
        Theme.Label(new Rect(rect.x + 6f, rect.y, rect.width - 12f, rect.height), header, TextAnchor.LowerLeft, Theme.TextDim);
        Theme.Divider(rect.x + 4f, rect.yMax - 1f, rect.width - 8f);
    }

    private void DrawEntry(Rect rect, TimelineRow row, bool odd)
    {
        HistoryEntry entry = row.entry!;
        EntryText text = EntryText.Of(entry);
        Color accent = HistoryLooks.Color(entry.category);
        float hover = CoreWidgets.ListRow(rect, false, odd, accent);
        float x = rect.x;
        if (row.era != null)
        {
            Rect band = new(x + 2f, rect.y + 3f, BandWidth, rect.height - 6f);
            Theme.Fill(band, Theme.TechColor(row.era.level));
        }
        x += BandWidth + 8f;
        Theme.Label(new Rect(x, rect.y, DayWidth, rect.height), text.day, TextAnchor.MiddleRight, Theme.TextDim);
        x += DayWidth + 8f;
        CoreWidgets.DrawIcon(new Rect(x, rect.y + (rect.height - IconSize) / 2f, IconSize, IconSize), HistoryLooks.Icon(entry.category), text.tint ?? accent);
        x += IconSize + 8f;
        float right = rect.xMax - 6f;
        if (entry.reconstructed)
        {
            Rect mark = new(right - 16f, rect.y + (rect.height - 16f) / 2f, 16f, 16f);
            CoreWidgets.DrawIcon(mark, HistoryLooks.ReconstructedTex, Theme.TextFaint);
            right = mark.x - 6f;
        }
        Color color = entry.reconstructed ? Color.Lerp(Theme.TextDim, Theme.TextBright, hover) : Color.Lerp(Theme.TextBright, Color.white, hover);
        Theme.LabelTruncated(new Rect(x, rect.y, right - x, rect.height), text.text, TextAnchor.MiddleLeft, color);
        CoreWidgets.Tip(rect, text.text, text.tipBody);
        if (Widgets.ButtonInvisible(rect))
        {
            HistoryEntry clicked = entry;
            bool jump = inPlay;
            Failsafe.Later(() => EntryActions.Open(clicked, jump));
        }
    }
}
