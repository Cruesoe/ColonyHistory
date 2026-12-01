using System.Collections.Generic;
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
            Skin.Current.Empty(rect, emptyText);
            return;
        }
        Rect view = Skin.Current.BeginScroll(rect, ref scroll, rows.Count * Step);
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
        Skin.Current.EndScroll();
    }

    private static void DrawHeader(Rect rect, string header)
    {
        Skin.Current.Label(new Rect(rect.x + 6f, rect.y, rect.width - 12f, rect.height), header, TextAnchor.LowerLeft, Skin.Current.TextDim);
        Skin.Current.Divider(rect.x + 4f, rect.yMax - 1f, rect.width - 8f);
    }

    private void DrawEntry(Rect rect, TimelineRow row, bool odd)
    {
        HistoryEntry entry = row.entry!;
        EntryText text = EntryText.Of(entry);
        Color accent = HistoryLooks.Color(entry.category);
        float hover = Skin.Current.ListRow(rect, false, odd, accent);
        float x = rect.x;
        if (row.era != null)
        {
            Rect band = new(x + 2f, rect.y + 3f, BandWidth, rect.height - 6f);
            Skin.Current.Fill(band, Skin.Current.TechColor(row.era.level));
        }
        x += BandWidth + 8f;
        Skin.Current.Label(new Rect(x, rect.y, DayWidth, rect.height), text.day, TextAnchor.MiddleRight, Skin.Current.TextDim);
        x += DayWidth + 8f;
        Skin.Current.DrawIcon(new Rect(x, rect.y + (rect.height - IconSize) / 2f, IconSize, IconSize), HistoryLooks.Icon(entry.category), text.tint ?? accent);
        x += IconSize + 8f;
        float right = rect.xMax - 6f;
        if (entry.reconstructed)
        {
            Rect mark = new(right - 16f, rect.y + (rect.height - 16f) / 2f, 16f, 16f);
            Skin.Current.DrawIcon(mark, HistoryLooks.ReconstructedTex, Skin.Current.TextFaint);
            right = mark.x - 6f;
        }
        Color color = entry.reconstructed ? Color.Lerp(Skin.Current.TextDim, Skin.Current.TextBright, hover) : Color.Lerp(Skin.Current.TextBright, Color.white, hover);
        Skin.Current.LabelTruncated(new Rect(x, rect.y, right - x, rect.height), text.text, TextAnchor.MiddleLeft, color);
        Skin.Current.Tip(rect, text.text, text.tipBody);
        if (Widgets.ButtonInvisible(rect))
        {
            HistoryEntry clicked = entry;
            bool jump = inPlay;
            Skin.Current.Later(() => EntryActions.Open(clicked, jump));
        }
    }
}
