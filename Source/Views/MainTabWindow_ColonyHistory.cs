using System;
using System.Collections.Generic;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace ColonyHistory.Views;

public class MainTabWindow_ColonyHistory : MainTabWindow
{
    public const string Part = "Colony History";
    private const float TitleHeight = 40f;
    private const float Pad = 6f;
    private const float SideWidth = 280f;
    private const float ControlHeight = 28f;
    private const float MinSearchWidth = 140f;
    private const float MaxSearchWidth = 260f;
    private const float FilterRow = 26f;
    private const string SearchControl = "ColonyHistory_Search";

    // Session lifetime, from translations only
    private static string? failed;
    private static string? searchHint;
    private static string? searchTitle;
    private static string? searchTip;
    private static string? filtersTitle;
    private static string? showTitle;
    private static string? allLabel;
    private static string? noneLabel;
    private static string? colonistTitle;
    private static string? everyone;
    private static string? colonistTip;
    private static string? erasTitle;
    private static string? eraTip;
    private static string? empty;
    private static string? newestTitle;
    private static string? oldestTitle;
    private static string? sortTip;

    private static bool sideFolded;
    private static readonly object[] tickGroups = Boxed();

    private readonly Action draw;
    private readonly Action close;
    private readonly TimelineList list = new(inPlay: true);
    private Rect inner;
    private float openedAt;
    private Vector2 sideScroll;
    private int labelled = -1;
    private string searchFound = "";
    private string title = "";

    public MainTabWindow_ColonyHistory()
    {
        doWindowBackground = false;
        draw = DrawContents;
        close = () => Failsafe.Later(() => Find.MainTabsRoot.EscapeCurrentTab());
    }

    protected override float Margin => 0f;

    public override Vector2 RequestedTabSize
    {
        get
        {
            float height = Mathf.Clamp(UI.screenHeight * 0.8f, 560f, 900f);
            return ColonyHistoryMod.Settings.size.Size(new Vector2(1060f, height));
        }
    }

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        ColonyHistoryMod.Settings.size.Follow(this, RequestedTabSize);
    }

    public override void PreOpen()
    {
        failed ??= "ColonyHistory_Failed".Translate();
        searchHint ??= "ColonyHistory_SearchHint".Translate();
        searchTitle ??= "ColonyHistory_Search".Translate();
        searchTip ??= "ColonyHistory_SearchTip".Translate();
        filtersTitle ??= "ColonyHistory_Filters".Translate();
        showTitle ??= "ColonyHistory_Show".Translate();
        allLabel ??= "ColonyHistory_All".Translate();
        noneLabel ??= "ColonyHistory_None".Translate();
        colonistTitle ??= "ColonyHistory_Colonist".Translate();
        everyone ??= "ColonyHistory_Everyone".Translate();
        colonistTip ??= "ColonyHistory_ColonistTip".Translate();
        erasTitle ??= "ColonyHistory_Eras".Translate();
        eraTip ??= "ColonyHistory_EraTip".Translate();
        empty ??= "ColonyHistory_Empty".Translate();
        newestTitle ??= "ColonyHistory_NewestFirst".Translate();
        oldestTitle ??= "ColonyHistory_OldestFirst".Translate();
        sortTip ??= "ColonyHistory_SortTip".Translate();
        base.PreOpen();
        HistoryView.SetDirty();
        labelled = -1;
        title = def.LabelCap;
    }

    public override void PostOpen()
    {
        base.PostOpen();
        openedAt = ThemeMotion.Now;
    }

    private float Age => ThemeMotion.On ? ThemeMotion.Now - openedAt : float.MaxValue;

    public override void DoWindowContents(Rect inRect)
    {
        HistoryView.Refresh();
        if (labelled != HistoryView.version)
        {
            labelled = HistoryView.version;
            searchFound = "ColonyHistory_SearchFound".Translate(HistoryView.shownCount);
        }
        inner = inRect;
        if (Failsafe.Failed(Part))
        {
            Rounded.WindowBackground(inRect, Corners.TopRight);
            CoreWidgets.Empty(inRect, failed);
            return;
        }
        try
        {
            Failsafe.Run(Part, draw);
        }
        finally
        {
            Theme.CloseScrolls();
            Theme.Reset();
        }
    }

    private void DrawContents()
    {
        SearchField.StopOnClickAway();
        Rounded.WindowBackground(inner, Corners.TopRight);
        Rect rect = inner.ContractedBy(Pad);
        Rect titleBar = new(rect.x, rect.y, rect.width, TitleHeight);
        TitleBar(titleBar);
        Rect body = new(rect.x, titleBar.yMax + Pad, rect.width, rect.yMax - titleBar.yMax - Pad);
        float side = SidePanel.Width(sideFolded, SideWidth);
        Rect sideRect = new(body.x, body.y, side, body.height);
        if (SidePanel.Begin(sideRect, filtersTitle, HistoryLooks.FiltersTex, ref sideFolded, SidePanel.Side.Left, out Rect sideInner, out _, out _))
            Filters(sideInner);
        Rect listRect = new(sideRect.xMax + Pad, body.y, body.xMax - sideRect.xMax - Pad, body.height);
        Rect listInner = CoreWidgets.Panel(listRect, HistoryView.filter.pawnId == null ? title : HistoryView.filter.pawnName, HistoryLooks.TimelineTex);
        list.Draw(listInner, HistoryView.rows, empty!);
    }

    private void TitleBar(Rect rect)
    {
        Rect room = CoreWidgets.TitleBar(rect, HistoryLooks.TitleTex, title, Age, close, ColonyHistoryMod.Instance);
        float y = Mathf.Round(rect.center.y - ControlHeight / 2f);
        TimelineFilter filter = HistoryView.filter;
        float right = room.xMax;
        Texture2D sortIcon = filter.newestFirst ? CoreWidgets.SortDescendingTex : CoreWidgets.SortAscendingTex;
        if (CoreWidgets.TitleTool(rect, ref right, sortIcon, filter.newestFirst ? newestTitle : oldestTitle, sortTip))
        {
            filter.newestFirst = !filter.newestFirst;
            list.ToTop();
            HistoryView.SetDirty();
        }
        float searchWidth = Mathf.Clamp(right - 4f - room.x - 32f, MinSearchWidth, MaxSearchWidth);
        Rect search = new(right - searchWidth, y, searchWidth, ControlHeight);
        if (SearchField.Draw(search, ref filter.search, SearchControl, searchHint, searchFound))
        {
            list.ToTop();
            HistoryView.SetDirty();
        }
        CoreWidgets.Tip(search, searchTitle, searchTip);
        CoreWidgets.SummaryStrip(new Rect(room.x + 16f, y, search.x - 12f - room.x - 16f, ControlHeight), HistoryView.stats);
    }

    private void Filters(Rect rect)
    {
        float height = FiltersHeight();
        Rect view = Theme.BeginScroll(rect, ref sideScroll, height);
        float y = 0f;
        float width = view.width;
        TimelineFilter filter = HistoryView.filter;

        SectionWithButtons(ref y, width, showTitle!);
        HistoryCategory[] categories = HistoryLooks.Categories;
        for (int i = 0; i < categories.Length; i++)
        {
            CategoryRow(new Rect(0f, y, width, FilterRow), categories[i]);
            y += FilterRow + 2f;
        }

        y += 8f;
        CoreWidgets.Section(ref y, 0f, width, colonistTitle);
        Rect pick = new(0f, y + 2f, width, ControlHeight);
        string current = filter.pawnId == null ? everyone! : filter.pawnName;
        if (CoreWidgets.Button(pick, current, HistoryLooks.ColonistsTex, Theme.HighlightGray, true, colonistTip, GameFont.Small, colonistTitle, filter.pawnId != null))
        {
            Rect under = UI.GUIToScreenRect(pick);
            Failsafe.Later(() => Find.WindowStack.Add(new ChoiceMenu(colonistTitle, HistoryLooks.ColonistsTex, ColonistChoices, under)));
        }
        y = pick.yMax + 10f;

        CoreWidgets.Section(ref y, 0f, width, erasTitle);
        for (int i = 0; i < HistoryView.eras.Count; i++)
        {
            EraRow(new Rect(0f, y, width, FilterRow), HistoryView.eras[i], HistoryView.eraDays[i]);
            y += FilterRow + 2f;
        }
        Theme.EndScroll();
    }

    private static float FiltersHeight() => 24f + HistoryLooks.Categories.Length * (FilterRow + 2f) + 8f + 24f + ControlHeight + 12f + 24f + HistoryView.eras.Count * (FilterRow + 2f) + 4f;

    private static void SectionWithButtons(ref float y, float width, string title)
    {
        float buttonWidth = Mathf.Max(CoreWidgets.Width(allLabel!), CoreWidgets.Width(noneLabel!)) + 16f;
        Rect none = new(width - buttonWidth, y + 1f, buttonWidth, 22f);
        Rect all = new(none.x - 4f - buttonWidth, y + 1f, buttonWidth, 22f);
        HashSet<HistoryCategory> hidden = HistoryView.filter.hidden;
        if (CoreWidgets.Button(all, allLabel!, null, Theme.HighlightGray, hidden.Count > 0))
        {
            hidden.Clear();
            HistoryView.SetDirty();
        }
        if (CoreWidgets.Button(none, noneLabel!, null, Theme.HighlightGray, hidden.Count < HistoryLooks.Categories.Length))
        {
            hidden.UnionWith(HistoryLooks.Categories);
            HistoryView.SetDirty();
        }
        float sectionY = y;
        CoreWidgets.Section(ref sectionY, 0f, all.x - 4f, title);
        y = sectionY;
    }

    private static void CategoryRow(Rect rect, HistoryCategory category)
    {
        HashSet<HistoryCategory> hidden = HistoryView.filter.hidden;
        bool on = !hidden.Contains(category);
        Color accent = HistoryLooks.Color(category);
        float hover = ThemeMotion.Hover(rect, 52817 + (int)category, Mouse.IsOver(rect));
        if (hover > 0f)
            Rounded.Fill(rect, new Color(1f, 1f, 1f, 0.05f * hover));
        Rect tick = new(rect.x + 2f, rect.y + 1f, 24f, 24f);
        bool? picked = CoreWidgets.Tick(tick, tickGroups[(int)category], on, accent);
        CoreWidgets.DrawIcon(new Rect(tick.xMax + 6f, rect.y + 4f, 18f, 18f), HistoryLooks.Icon(category), on ? accent : Theme.TextFaint);
        float countWidth = 48f;
        Rect label = new(tick.xMax + 30f, rect.y, rect.width - tick.xMax - 30f - countWidth, rect.height);
        Theme.LabelTruncated(label, HistoryLooks.Label(category), TextAnchor.MiddleLeft, on ? Theme.TextBright : Theme.TextDim);
        Theme.Label(new Rect(rect.xMax - countWidth - 4f, rect.y, countWidth, rect.height), HistoryView.totals[(int)category].ToString(), TextAnchor.MiddleRight, Theme.TextDim);
        CoreWidgets.Tip(rect, HistoryLooks.Label(category), HistoryLooks.Tip(category));
        bool clicked = picked.HasValue || Widgets.ButtonInvisible(new Rect(tick.xMax, rect.y, rect.xMax - tick.xMax, rect.height));
        if (!clicked)
            return;
        if (on)
            hidden.Add(category);
        else
            hidden.Remove(category);
        HistoryView.SetDirty();
    }

    private static void EraRow(Rect rect, EraSpan era, string days)
    {
        TimelineFilter filter = HistoryView.filter;
        bool selected = filter.era == era;
        Color color = Theme.TechColor(era.level);
        float hover = CoreWidgets.ListRow(rect, selected, false, color);
        Theme.Fill(new Rect(rect.x + 4f, rect.y + 5f, 6f, rect.height - 10f), color);
        float dayWidth = Mathf.Min(CoreWidgets.Width(days) + 4f, rect.width * 0.45f);
        Theme.LabelTruncated(new Rect(rect.x + 16f, rect.y, rect.width - 24f - dayWidth, rect.height), era.label, TextAnchor.MiddleLeft, era.current ? Color.white : Color.Lerp(Theme.TextBright, Color.white, hover));
        Theme.Label(new Rect(rect.xMax - dayWidth - 4f, rect.y, dayWidth, rect.height), days, TextAnchor.MiddleRight, era.current ? Theme.TextYellow : Theme.TextDim);
        CoreWidgets.Tip(rect, era.label, eraTip);
        if (Widgets.ButtonInvisible(rect))
        {
            filter.era = selected ? null : era;
            HistoryView.SetDirty();
        }
    }

    private static object[] Boxed()
    {
        object[] groups = new object[HistoryLooks.Categories.Length];
        for (int i = 0; i < groups.Length; i++)
            groups[i] = HistoryLooks.Categories[i];
        return groups;
    }

    private static List<ChoiceSection> ColonistChoices()
    {
        TimelineFilter filter = HistoryView.filter;
        ChoiceSection section = new();
        section.items.Add(new ChoiceItem
        {
            label = everyone,
            icon = HistoryLooks.ColonistsTex,
            on = filter.pawnId == null,
            action = () =>
            {
                filter.pawnId = null;
                filter.pawnName = "";
                HistoryView.SetDirty();
            },
        });
        List<ColonistChoice> colonists = HistoryView.colonists;
        for (int i = 0; i < colonists.Count; i++)
        {
            ColonistChoice choice = colonists[i];
            section.items.Add(new ChoiceItem
            {
                label = choice.name,
                count = choice.count.ToString(),
                on = filter.pawnId == choice.id,
                search = choice.name,
                action = () =>
                {
                    filter.pawnId = choice.id;
                    filter.pawnName = choice.name;
                    HistoryView.SetDirty();
                },
            });
        }
        return new List<ChoiceSection> { section };
    }
}
