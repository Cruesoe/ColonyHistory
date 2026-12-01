using System;
using System.Collections.Generic;
using RimWorld;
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
    private static readonly Func<List<Choice>> colonistChoices = ColonistChoices;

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
        close = () => Find.MainTabsRoot.EscapeCurrentTab();
    }

    protected override float Margin => 0f;

    private static Skin S => Skin.Current;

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
        openedAt = S.Now;
    }

    private float Age => S.Animates ? S.Now - openedAt : float.MaxValue;

    public override void DoWindowContents(Rect inRect)
    {
        HistoryView.Refresh();
        if (labelled != HistoryView.version)
        {
            labelled = HistoryView.version;
            searchFound = "ColonyHistory_SearchFound".Translate(HistoryView.shownCount);
        }
        inner = inRect;
        if (S.Failed(Part))
            Skin.FallBack(null);
        try
        {
            if (!S.Run(Part, draw))
                Skin.FallBack(null);
        }
        catch (Exception ex) when (Skin.Themed)
        {
            Skin.FallBack(ex);
        }
    }

    private void DrawContents()
    {
        Skin s = S;
        s.StopSearchOnClickAway();
        s.WindowBackground(inner);
        Rect rect = inner.ContractedBy(Pad);
        Rect titleBar = new(rect.x, rect.y, rect.width, TitleHeight);
        TitleBar(titleBar);
        Rect body = new(rect.x, titleBar.yMax + Pad, rect.width, rect.yMax - titleBar.yMax - Pad);
        float side = s.SideWidth(sideFolded, SideWidth);
        Rect sideRect = new(body.x, body.y, side, body.height);
        if (s.SidePanel(sideRect, filtersTitle!, HistoryLooks.FiltersTex, ref sideFolded, out Rect sideInner))
            Filters(sideInner);
        Rect listRect = new(sideRect.xMax + Pad, body.y, body.xMax - sideRect.xMax - Pad, body.height);
        Rect listInner = s.Panel(listRect, HistoryView.filter.pawnId == null ? title : HistoryView.filter.pawnName, HistoryLooks.TimelineTex);
        list.Draw(listInner, HistoryView.rows, empty!);
    }

    private void TitleBar(Rect rect)
    {
        Skin s = S;
        Rect room = s.TitleBar(rect, HistoryLooks.TitleTex, title, Age, close);
        float y = Mathf.Round(rect.center.y - ControlHeight / 2f);
        TimelineFilter filter = HistoryView.filter;
        float right = room.xMax;
        Texture2D? sortIcon = s.Icon(filter.newestFirst ? "sort-descending" : "sort-ascending");
        if (s.TitleTool(rect, ref right, sortIcon, filter.newestFirst ? newestTitle! : oldestTitle!, sortTip!))
        {
            filter.newestFirst = !filter.newestFirst;
            list.ToTop();
            HistoryView.SetDirty();
        }
        float searchWidth = Mathf.Clamp(right - 4f - room.x - 32f, MinSearchWidth, MaxSearchWidth);
        Rect search = new(right - searchWidth, y, searchWidth, ControlHeight);
        if (s.Search(search, ref filter.search, SearchControl, searchHint!, searchFound))
        {
            list.ToTop();
            HistoryView.SetDirty();
        }
        s.Tip(search, searchTitle!, searchTip);
        s.SummaryStrip(new Rect(room.x + 16f, y, search.x - 12f - room.x - 16f, ControlHeight), HistoryView.stats);
    }

    private void Filters(Rect rect)
    {
        Skin s = S;
        float height = FiltersHeight();
        Rect view = s.BeginScroll(rect, ref sideScroll, height);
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
        s.Section(ref y, 0f, width, colonistTitle!);
        Rect pick = new(0f, y + 2f, width, ControlHeight);
        string current = filter.pawnId == null ? everyone! : filter.pawnName;
        if (s.Button(pick, current, HistoryLooks.ColonistsTex, s.Gray, true, colonistTip, colonistTitle, filter.pawnId != null))
        {
            Rect under = UI.GUIToScreenRect(pick);
            s.Later(() => S.OpenChoices(colonistTitle!, HistoryLooks.ColonistsTex, colonistChoices, under));
        }
        y = pick.yMax + 10f;

        s.Section(ref y, 0f, width, erasTitle!);
        for (int i = 0; i < HistoryView.eras.Count; i++)
        {
            EraRow(new Rect(0f, y, width, FilterRow), HistoryView.eras[i], HistoryView.eraDays[i]);
            y += FilterRow + 2f;
        }
        s.EndScroll();
    }

    private static float FiltersHeight() => 24f + HistoryLooks.Categories.Length * (FilterRow + 2f) + 8f + 24f + ControlHeight + 12f + 24f + HistoryView.eras.Count * (FilterRow + 2f) + 4f;

    private static void SectionWithButtons(ref float y, float width, string title)
    {
        Skin s = S;
        float buttonWidth = Mathf.Max(s.TextWidth(allLabel!), s.TextWidth(noneLabel!)) + 16f;
        Rect none = new(width - buttonWidth, y + 1f, buttonWidth, 22f);
        Rect all = new(none.x - 4f - buttonWidth, y + 1f, buttonWidth, 22f);
        HashSet<HistoryCategory> hidden = HistoryView.filter.hidden;
        if (s.Button(all, allLabel!, null, s.Gray, hidden.Count > 0))
        {
            hidden.Clear();
            HistoryView.SetDirty();
        }
        if (s.Button(none, noneLabel!, null, s.Gray, hidden.Count < HistoryLooks.Categories.Length))
        {
            hidden.UnionWith(HistoryLooks.Categories);
            HistoryView.SetDirty();
        }
        float sectionY = y;
        s.Section(ref sectionY, 0f, all.x - 4f, title);
        y = sectionY;
    }

    private static void CategoryRow(Rect rect, HistoryCategory category)
    {
        Skin s = S;
        HashSet<HistoryCategory> hidden = HistoryView.filter.hidden;
        bool on = !hidden.Contains(category);
        Color accent = HistoryLooks.Color(category);
        s.HoverFill(rect, 52817 + (int)category);
        Rect tick = new(rect.x + 2f, rect.y + 1f, 24f, 24f);
        bool? picked = s.Tick(tick, tickGroups[(int)category], on, accent);
        Texture2D? icon = HistoryLooks.Icon(category);
        s.DrawIcon(new Rect(tick.xMax + 6f, rect.y + 4f, 18f, 18f), icon, on ? accent : s.TextFaint);
        float labelX = icon == null ? tick.xMax + 6f : tick.xMax + 30f;
        float countWidth = 48f;
        Rect label = new(labelX, rect.y, rect.xMax - labelX - countWidth, rect.height);
        s.LabelTruncated(label, HistoryLooks.Label(category), TextAnchor.MiddleLeft, on ? (icon == null ? accent : s.TextBright) : s.TextDim);
        s.Label(new Rect(rect.xMax - countWidth - 4f, rect.y, countWidth, rect.height), HistoryView.totalTexts[(int)category], TextAnchor.MiddleRight, s.TextDim);
        s.Tip(rect, HistoryLooks.Label(category), HistoryLooks.Tip(category));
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
        Skin s = S;
        TimelineFilter filter = HistoryView.filter;
        bool selected = filter.era == era;
        Color color = s.TechColor(era.level);
        float hover = s.ListRow(rect, selected, false, color);
        s.Fill(new Rect(rect.x + 4f, rect.y + 5f, 6f, rect.height - 10f), color);
        float dayWidth = Mathf.Min(s.TextWidth(days) + 4f, rect.width * 0.45f);
        s.LabelTruncated(new Rect(rect.x + 16f, rect.y, rect.width - 24f - dayWidth, rect.height), era.label, TextAnchor.MiddleLeft, era.current ? Color.white : Color.Lerp(s.TextBright, Color.white, hover));
        s.Label(new Rect(rect.xMax - dayWidth - 4f, rect.y, dayWidth, rect.height), days, TextAnchor.MiddleRight, era.current ? s.TextYellow : s.TextDim);
        s.Tip(rect, era.label, eraTip);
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

    private static List<Choice> ColonistChoices()
    {
        TimelineFilter filter = HistoryView.filter;
        List<Choice> choices = new()
        {
            new Choice
            {
                label = everyone!,
                on = filter.pawnId == null,
                action = () =>
                {
                    filter.pawnId = null;
                    filter.pawnName = "";
                    HistoryView.SetDirty();
                },
            },
        };
        List<ColonistChoice> colonists = HistoryView.colonists;
        for (int i = 0; i < colonists.Count; i++)
        {
            ColonistChoice choice = colonists[i];
            choices.Add(new Choice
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
        return choices;
    }
}
