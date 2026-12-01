using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ColonyHistory.Endings;

// The chronicle as an open book: two pages a spread, turned by the arrows, the keyboard, the mouse wheel or the index below
public class BookView
{
    private const float SideRoom = 80f;
    private const float BoardRoom = 18f;
    private const float IndexHeight = 18f;
    private const float IndexGap = 22f;
    private const float PageAspect = 0.74f;
    private const float PadX = 44f;
    private const float PadTop = 36f;
    private const float PadBottom = 48f;
    private const float TurnSeconds = 0.35f;
    private const float TurnSlide = 18f;
    private const float PortraitSize = 100f;
    private const float IdeoIconSize = 64f;
    private const float IdeoAreaWidth = 360f;
    private const float StatWidth = 380f;

    private readonly EndingSnapshot snapshot;
    private readonly ChronicleBook book = new();
    private readonly string chronicleOf = "ColonyHistory_Book_ChronicleOf".Translate();
    private readonly string colonyTitle = "ColonyHistory_Book_ColonyPage".Translate();
    private readonly string erasTitle = "ColonyHistory_Eras".Translate();
    private readonly string wealthTitle = "ColonyHistory_Book_FinalWealth".Translate();
    private readonly string rosterTitle = "ColonyHistory_Book_RosterPage".Translate();
    private readonly string diedLabel = "ColonyHistory_Status_Died".Translate();
    private readonly string ideoTitle = "ColonyHistory_Book_Ideoligion".Translate();
    private readonly string ideoClickTip = "ColonyHistory_Ideo_ClickTip".Translate();
    private readonly string endText = "ColonyHistory_Book_End".Translate();
    private readonly string quietYear = "ColonyHistory_Book_Quiet".Translate();
    private readonly Func<string>[] statTips;
    private readonly Action?[] statClicks;
    private int spread;
    private float turnedAt = -10f;
    private int turnDirection;

    public BookView(EndingSnapshot snapshot)
    {
        this.snapshot = snapshot;
        statTips = new Func<string>[snapshot.stats.Count];
        statClicks = new Action?[snapshot.stats.Count];
        string clickHint = "ColonyHistory_Stat_ClickTip".Translate();
        for (int i = 0; i < snapshot.stats.Count; i++)
        {
            EndingStat stat = snapshot.stats[i];
            string tip = stat.HasList ? stat.tip + "\n\n" + clickHint : stat.tip;
            statTips[i] = () => tip;
            if (stat.HasList)
                statClicks[i] = () => Find.WindowStack.Add(new Dialog_StatList(stat, snapshot));
        }
    }

    private static Skin S => Skin.Current;

    public void Draw(Rect area, bool live)
    {
        float height = area.height - IndexHeight - IndexGap - BoardRoom * 2f;
        float pageWidth = Mathf.Floor(Mathf.Min((area.width - SideRoom * 2f - BoardRoom * 2f) / 2f, height * PageAspect));
        float x = Mathf.Round(area.center.x - pageWidth);
        Rect left = new(x, area.y + BoardRoom, pageWidth, height);
        Rect right = new(x + pageWidth, left.y, pageWidth, height);
        book.Layout(snapshot, new Vector2(pageWidth - PadX * 2f, height - PadTop - PadBottom));
        spread = Mathf.Clamp(spread, 0, Mathf.Max(0, book.Spreads - 1));
        if (live && !Find.WindowStack.IsOpen<Views.HistoryPopup>())
            Keys();
        BookInk.Book(left, right);
        float turned = Mathf.Clamp01((Time.realtimeSinceStartup - turnedAt) / TurnSeconds);
        float slide = turnDirection * (1f - turned) * TurnSlide;
        Page(left, slide, book.pages[spread * 2], live && turned >= 1f);
        Page(right, slide, book.pages[spread * 2 + 1], live && turned >= 1f);
        if (turned < 1f)
        {
            Color veil = new(BookInk.Paper.r, BookInk.Paper.g, BookInk.Paper.b, 1f - turned);
            Widgets.DrawBoxSolid(Body(left).ExpandedBy(TurnSlide + 6f, 8f), veil);
            Widgets.DrawBoxSolid(Body(right).ExpandedBy(TurnSlide + 6f, 8f), veil);
        }
        Rect board = new(left.x - BoardRoom, left.y - BoardRoom, pageWidth * 2f + BoardRoom * 2f, height + BoardRoom * 2f);
        Arrow(new Rect(board.x - SideRoom + 16f, board.center.y - 32f, 48f, 64f), -1, live);
        Arrow(new Rect(board.xMax + SideRoom - 64f, board.center.y - 32f, 48f, 64f), 1, live);
        Index(new Rect(board.x, board.yMax + IndexGap - 4f, board.width, IndexHeight), live);
    }

    private static Rect Body(Rect page) => new(page.x + PadX, page.y + PadTop, page.width - PadX * 2f, page.height - PadTop - PadBottom);

    private void Turn(int to)
    {
        to = Mathf.Clamp(to, 0, book.Spreads - 1);
        if (to == spread)
            return;
        turnDirection = to > spread ? 1 : -1;
        spread = to;
        turnedAt = Time.realtimeSinceStartup;
        SoundDefOf.PageChange.PlayOneShotOnCamera();
    }

    private void Keys()
    {
        Event e = Event.current;
        if (e.type == EventType.KeyDown)
        {
            if (e.keyCode is KeyCode.RightArrow or KeyCode.PageDown or KeyCode.D)
            {
                Turn(spread + 1);
                e.Use();
            }
            else if (e.keyCode is KeyCode.LeftArrow or KeyCode.PageUp or KeyCode.A)
            {
                Turn(spread - 1);
                e.Use();
            }
            else if (e.keyCode == KeyCode.Home)
            {
                Turn(0);
                e.Use();
            }
            else if (e.keyCode == KeyCode.End)
            {
                Turn(book.Spreads - 1);
                e.Use();
            }
        }
        else if (e.type == EventType.ScrollWheel)
        {
            Turn(spread + (e.delta.y > 0f ? 1 : -1));
            e.Use();
        }
    }

    private void Arrow(Rect rect, int direction, bool live)
    {
        int to = spread + direction;
        bool can = to >= 0 && to < book.Spreads;
        Color color = !can ? new Color(1f, 1f, 1f, 0.12f) : Mouse.IsOver(rect) ? Color.white : new Color(1f, 1f, 1f, 0.55f);
        GUI.color = color;
        GUI.DrawTexture(rect, direction < 0 ? TexUI.ArrowTexLeft : TexUI.ArrowTexRight, ScaleMode.ScaleToFit);
        GUI.color = Color.white;
        if (can && live && Widgets.ButtonInvisible(rect))
            Turn(to);
    }

    private void Index(Rect rect, bool live)
    {
        int count = book.Spreads;
        if (count <= 1)
            return;
        float step = Mathf.Min(40f, rect.width / count);
        float x = Mathf.Round(rect.center.x - step * count / 2f);
        for (int i = 0; i < count; i++)
        {
            Rect slot = new(x + i * step, rect.y, step, rect.height);
            Rect mark = new(slot.x + 2f, slot.center.y - 2f, slot.width - 4f, 4f);
            bool over = Mouse.IsOver(slot);
            Color color = i == spread ? BookInk.Gold : over ? new Color(1f, 1f, 1f, 0.7f) : new Color(1f, 1f, 1f, 0.25f);
            Widgets.DrawBoxSolid(mark, color);
            if (over)
                TooltipHandler.TipRegion(slot, book.spreadLabels[i]);
            if (live && Widgets.ButtonInvisible(slot))
                Turn(i);
        }
    }

    private void Page(Rect page, float slide, BookPage content, bool live)
    {
        Rect body = Body(page);
        body.x += slide;
        switch (content.kind)
        {
            case BookPageKind.Title:
                TitlePage(body, live);
                break;
            case BookPageKind.Colony:
                ColonyPage(body, live);
                break;
            case BookPageKind.Year:
                YearPage(body, content, live);
                break;
            case BookPageKind.Roster:
                RosterPage(body, content, live);
                break;
            default:
                float y = body.center.y - 40f;
                BookInk.Ornament(body.center.x, y, body.width * 0.4f, BookInk.InkDim);
                BookInk.Big(new Rect(body.x, y + 12f, body.width, 60f), endText, 1.8f, BookInk.InkDim);
                break;
        }
        if (!content.number.NullOrEmpty())
            BookInk.Label(new Rect(page.x, page.yMax - PadBottom + 10f, page.width, 26f), content.number, TextAnchor.MiddleCenter, BookInk.InkDim);
    }

    private void TitlePage(Rect body, bool live)
    {
        float y = body.y + Mathf.Round(body.height * 0.1f);
        BookInk.Label(new Rect(body.x, y, body.width, 32f), chronicleOf, TextAnchor.MiddleCenter, BookInk.InkDim, GameFont.Medium);
        y += 36f;
        BookInk.Big(new Rect(body.x, y, body.width, 80f), snapshot.colonyName, 2.2f, BookInk.Ink);
        y += 88f;
        BookInk.Ornament(body.center.x, y, body.width * 0.6f, BookInk.InkDim);
        y += 12f;
        BookInk.Label(new Rect(body.x, y, body.width, 32f), snapshot.span, TextAnchor.MiddleCenter, BookInk.InkDim, GameFont.Medium);
        y += 52f;
        y += BookInk.Wrapped(new Rect(body.x, y, body.width, 60f), snapshot.heading, TextAnchor.UpperCenter, snapshot.victory ? BookInk.InkGold : BookInk.Ink, GameFont.Medium) + 6f;
        y += BookInk.Wrapped(new Rect(body.x, y, body.width, 48f), snapshot.lasted, TextAnchor.UpperCenter, BookInk.InkDim);
        y += 36f;
        BookInk.Label(new Rect(body.x, y, body.width, 30f), wealthTitle, TextAnchor.MiddleCenter, BookInk.InkGold, GameFont.Medium);
        y += 30f;
        BookInk.Big(new Rect(body.x, y, body.width, 56f), snapshot.finalWealth, 2f, BookInk.InkGold);
        if (snapshot.ideoName.NullOrEmpty())
            return;
        y += 84f;
        float top = y;
        BookInk.Label(new Rect(body.x, y, body.width, 30f), ideoTitle, TextAnchor.MiddleCenter, BookInk.InkGold, GameFont.Medium);
        y += 34f;
        Rect area = new(body.center.x - IdeoAreaWidth / 2f, top, IdeoAreaWidth, 34f + IdeoIconSize + 6f + 32f + 44f);
        if (Mouse.IsOver(area))
        {
            Widgets.DrawBoxSolid(area, BookInk.Hover);
            TooltipHandler.TipRegion(area, ideoClickTip);
        }
        if (live && snapshot.ideo != null && Widgets.ButtonInvisible(area))
        {
            Ideo ideo = snapshot.ideo;
            S.Later(() => Find.WindowStack.Add(new Dialog_Ideoligion(ideo)));
        }
        if (snapshot.ideoIcon != null)
        {
            GUI.color = snapshot.ideoColor;
            GUI.DrawTexture(new Rect(body.center.x - IdeoIconSize / 2f, y, IdeoIconSize, IdeoIconSize), snapshot.ideoIcon);
            GUI.color = Color.white;
            y += IdeoIconSize + 6f;
        }
        BookInk.LabelTruncated(new Rect(body.x, y, body.width, 32f), snapshot.ideoName, TextAnchor.MiddleCenter, BookInk.Ink, GameFont.Medium);
        y += 32f;
        BookInk.Wrapped(new Rect(body.x + 20f, y, body.width - 40f, 48f), snapshot.ideoMemes, TextAnchor.UpperCenter, BookInk.InkDim);
    }

    private void ColonyPage(Rect body, bool live)
    {
        float y = body.y;
        BookInk.Big(new Rect(body.x, y, body.width, 48f), colonyTitle, 1.6f, BookInk.Ink);
        y += 54f;
        BookInk.Ornament(body.center.x, y, body.width * 0.5f, BookInk.InkDim);
        y += 20f;
        float width = Mathf.Min(body.width, StatWidth);
        float x = body.center.x - width / 2f;
        for (int i = 0; i < snapshot.stats.Count; i++)
        {
            EndingStat stat = snapshot.stats[i];
            Stat(new Rect(x, y, width, ChronicleBook.RowHeight), stat.label, stat.value, BookInk.Ink, statTips[i], live ? statClicks[i] : null);
            y += ChronicleBook.RowHeight;
        }
        y += 30f;
        BookInk.Label(new Rect(body.x, y, body.width, 32f), erasTitle, TextAnchor.MiddleCenter, BookInk.Ink, GameFont.Medium);
        y += 38f;
        BookInk.Ornament(body.center.x, y, body.width * 0.3f, BookInk.InkDim);
        y += 14f;
        for (int i = 0; i < snapshot.eras.Count && y + ChronicleBook.RowHeight <= body.yMax; i++)
        {
            Rect row = new(x, y, width, ChronicleBook.RowHeight);
            Widgets.DrawBoxSolid(new Rect(row.x, row.y + 5f, 6f, row.height - 10f), S.TechColor(snapshot.eras[i].level));
            Stat(new Rect(row.x + 14f, row.y, row.width - 14f, row.height), snapshot.eras[i].label, snapshot.eraDays[i], BookInk.Ink, null);
            y += ChronicleBook.RowHeight;
        }
    }

    private static void Stat(Rect row, string label, string value, Color valueColor, Func<string>? tip, Action? click = null)
    {
        Text.Font = GameFont.Small;
        if (click != null && Mouse.IsOver(row))
            Widgets.DrawBoxSolid(row, BookInk.Hover);
        float valueWidth = Mathf.Min(Text.CalcSize(value).x + 4f, row.width * 0.6f);
        BookInk.LabelTruncated(new Rect(row.x, row.y, row.width - valueWidth - 6f, row.height), label, TextAnchor.MiddleLeft, BookInk.InkDim);
        BookInk.LabelTruncated(new Rect(row.xMax - valueWidth, row.y, valueWidth, row.height), value, TextAnchor.MiddleRight, valueColor);
        if (tip != null && Mouse.IsOver(row))
            TooltipHandler.TipRegion(row, tip, row.GetHashCode());
        if (click != null && Widgets.ButtonInvisible(row))
            S.Later(click);
    }

    private void YearPage(Rect body, BookPage page, bool live)
    {
        float y = body.y;
        for (int i = 0; i < page.years.Count; i++)
        {
            if (i > 0)
                y += ChronicleBook.YearGap;
            YearBlock block = page.years[i];
            Year(new Rect(body.x, y, body.width, block.height), block, live);
            y += block.height;
        }
    }

    private void Year(Rect area, YearBlock block, bool live)
    {
        ChronicleYear year = block.year;
        BookInk.Big(new Rect(area.x, area.y, area.width, 60f), year.label, 2.2f, BookInk.Ink);
        if (!year.eras.NullOrEmpty())
            BookInk.LabelTruncated(new Rect(area.x, area.y + 62f, area.width, 28f), year.eras, TextAnchor.MiddleCenter, BookInk.InkGold, GameFont.Medium);
        if (!year.summary.NullOrEmpty())
            BookInk.LabelTruncated(new Rect(area.x, area.y + 90f, area.width, 22f), year.summary, TextAnchor.MiddleCenter, BookInk.InkDim);
        BookInk.Ornament(area.center.x, area.y + ChronicleBook.YearHeadHeight - 10f, area.width * 0.5f, BookInk.InkDim);
        float y = area.y + ChronicleBook.YearHeadHeight;
        if (block.lines.Count == 0)
        {
            BookInk.Label(new Rect(area.x, y, area.width, ChronicleBook.QuietHeight), quietYear, TextAnchor.MiddleCenter, BookInk.InkDim);
            return;
        }
        foreach (BookLine line in block.lines)
        {
            if (line.header)
            {
                Rect head = new(area.x, y, area.width, ChronicleBook.QuadrumHeight);
                BookInk.Label(new Rect(head.x, head.y + 4f, head.width, head.height - 6f), line.text, TextAnchor.LowerLeft, BookInk.InkDim, GameFont.Medium);
                Widgets.DrawBoxSolid(new Rect(head.x, head.yMax - 1f, head.width, 1f), new Color(BookInk.InkDim.r, BookInk.InkDim.g, BookInk.InkDim.b, 0.35f));
                y += ChronicleBook.QuadrumHeight;
                continue;
            }
            Line(new Rect(area.x, y, area.width, ChronicleBook.RowHeight), line, live);
            y += ChronicleBook.RowHeight;
        }
        if (!block.more.NullOrEmpty())
            BookInk.Label(new Rect(area.x, area.yMax - ChronicleBook.RowHeight, area.width, ChronicleBook.RowHeight), block.more, TextAnchor.MiddleCenter, BookInk.InkDim);
    }

    private static void Line(Rect row, BookLine line, bool live)
    {
        bool over = Mouse.IsOver(row);
        if (over)
            Widgets.DrawBoxSolid(row, BookInk.Hover);
        Widgets.DrawBoxSolid(new Rect(row.x + 4f, row.center.y - 3f, 6f, 6f), line.mark);
        BookInk.Label(new Rect(row.x + 18f, row.y, 46f, row.height), line.day, TextAnchor.MiddleLeft, BookInk.InkDim);
        BookInk.LabelTruncated(new Rect(row.x + 66f, row.y, row.width - 70f, row.height), line.text, TextAnchor.MiddleLeft, line.ink);
        if (over)
            TooltipHandler.TipRegion(row, line.tip);
        if (live && line.entry != null && Widgets.ButtonInvisible(row))
        {
            HistoryEntry clicked = line.entry;
            S.Later(() => Views.EntryActions.Open(clicked, inPlay: false));
        }
    }

    private void RosterPage(Rect body, BookPage page, bool live)
    {
        BookInk.Big(new Rect(body.x, body.y, body.width, 44f), rosterTitle, 1.6f, BookInk.Ink);
        BookInk.Ornament(body.center.x, body.y + 50f, body.width * 0.5f, BookInk.InkDim);
        float step = ChronicleBook.CardWidth + ChronicleBook.CardGap;
        int columns = Mathf.Max(1, Mathf.FloorToInt((body.width + ChronicleBook.CardGap) / step));
        float gridWidth = Mathf.Min(columns, page.rosterCount) * step - ChronicleBook.CardGap;
        float x = Mathf.Round(body.center.x - gridWidth / 2f);
        float y = body.y + ChronicleBook.RosterHeadHeight;
        for (int i = 0; i < page.rosterCount; i++)
        {
            Rect card = new(x + (i % columns) * step, y + (i / columns) * (ChronicleBook.CardHeight + ChronicleBook.CardGap), ChronicleBook.CardWidth, ChronicleBook.CardHeight);
            Card(card, snapshot.colonists[page.rosterStart + i], live);
        }
    }

    private void Card(Rect rect, EndingColonist colonist, bool live)
    {
        if (Mouse.IsOver(rect))
            Widgets.DrawBoxSolid(rect, BookInk.Hover);
        Rect slot = new(rect.x + (rect.width - PortraitSize) / 2f, rect.y + 6f, PortraitSize, PortraitSize);
        try
        {
            if (colonist.dead)
                S.DeadPortrait(slot, colonist.pawn, BookInk.InkRed);
            else
                S.Portrait(slot, colonist.pawn, colonist.Featured ? colonist.HonorColor : BookInk.InkDim);
        }
        catch (Exception)
        {
            // A wiped pawn's portrait can fail to render; the card still shows their name
        }
        float y = slot.yMax + 4f;
        BookInk.LabelTruncated(new Rect(rect.x + 2f, y, rect.width - 4f, 22f), colonist.name, TextAnchor.MiddleCenter, BookInk.Ink);
        y += 20f;
        if (colonist.dead && !colonist.deathCause.NullOrEmpty())
        {
            BookInk.Label(new Rect(rect.x + 2f, y, rect.width - 4f, 20f), diedLabel, TextAnchor.MiddleCenter, BookInk.InkRed);
            y += 20f;
            y += BookInk.Wrapped(new Rect(rect.x + 2f, y, rect.width - 4f, 40f), colonist.deathCause, TextAnchor.UpperCenter, BookInk.InkRed);
        }
        else
        {
            BookInk.LabelTruncated(new Rect(rect.x + 2f, y, rect.width - 4f, 20f), colonist.status, TextAnchor.MiddleCenter, colonist.dead ? BookInk.InkRed : BookInk.InkDim);
            y += 20f;
        }
        if (colonist.Featured)
            BookInk.LabelTruncated(new Rect(rect.x + 2f, y, rect.width - 4f, 20f), colonist.HonorLabel, TextAnchor.MiddleCenter, BookInk.OnPaper(colonist.HonorColor));
        S.Tip(rect, colonist.name, colonist.status);
        if (live && Widgets.ButtonInvisible(rect))
        {
            EndingColonist clicked = colonist;
            S.Later(() => Find.WindowStack.Add(new Dialog_ColonistStory(ColonistStory.Build(clicked, snapshot.colonists, snapshot.eras))));
        }
    }
}
