using System;
using System.Collections.Generic;
using ColonyHistory;
using ColonyHistory.Views;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace ColonyHistoryUIRethemed;

[StaticConstructorOnStartup]
public class CoreSkin : Skin
{
    // Core's own portrait framing
    private static readonly Vector3 CorePortraitOffset = new(0f, 0f, 0.3f);
    private const float CorePortraitZoom = 1.28205f;

    // Session lifetime: Phosphor icons by name, loaded on first use
    private readonly Dictionary<string, Texture2D?> icons = new();
    private readonly List<SummaryStat> summary = new();
    private Action? close;
    private Action? closeLater;

    static CoreSkin()
    {
        Use(new CoreSkin());
        SettingsWindow.UseTheme(ColonyHistoryMod.Instance);
    }

    public override Color TextBright => Theme.TextBright;
    public override Color TextDim => Theme.TextDim;
    public override Color TextFaint => Theme.TextFaint;
    public override Color TextYellow => Theme.TextYellow;
    public override Color TextRed => Theme.TextRed;
    public override Color TextGreen => Theme.TextGreen;
    public override Color Gray => Theme.HighlightGray;
    public override Color Green => Theme.HighlightGreen;
    public override Color RedAccent => Theme.HighlightRed;
    public override Color Blue => Theme.HighlightBlue;
    public override float Now => ThemeMotion.Now;
    public override bool Animates => ThemeMotion.On;
    public override float TabHeight => CoreWidgets.TabHeight;

    public override Texture2D? Icon(string name)
    {
        if (!icons.TryGetValue(name, out Texture2D? icon))
        {
            icon = CoreWidgets.Icon(name);
            icons[name] = icon;
        }
        return icon;
    }

    public override Color CategoryColor(HistoryCategory category) => Theme.ModColor(HistoryLooks.PackageId, HistoryLooks.Key(category));

    public override Color TechColor(TechLevel level) => Theme.TechColor(level);

    public override Color TextOn(Color fill) => CoreWidgets.TextOf(fill);

    public override bool Run(string part, Action draw)
    {
        try
        {
            return Failsafe.Run(part, draw);
        }
        finally
        {
            Theme.CloseScrolls();
            Theme.Reset();
        }
    }

    public override bool Failed(string part) => Failsafe.Failed(part);

    public override void Later(Action action) => Failsafe.Later(action);

    public override void Reset() => Theme.Reset();

    public override bool Fade(float alpha)
    {
        Theme.Opacity = alpha;
        return true;
    }

    public override void WindowBackground(Rect rect, bool allCorners = false, float alpha = 1f)
    {
        Rounded.WindowBackground(rect, allCorners ? Corners.All : Corners.TopRight, alpha);
    }

    public override Rect TitleBar(Rect bar, Texture2D? icon, string name, float age, Action? close)
    {
        if (close == null)
            return CoreWidgets.TitleBar(bar, icon, name, age, null);
        if (close != this.close)
        {
            this.close = close;
            closeLater = () => Failsafe.Later(close);
        }
        return CoreWidgets.TitleBar(bar, icon, name, age, closeLater, ColonyHistoryMod.Instance);
    }

    public override bool TitleTool(Rect bar, ref float right, Texture2D? icon, string title, string tip) => CoreWidgets.TitleTool(bar, ref right, icon, title, tip);

    public override void StopSearchOnClickAway() => SearchField.StopOnClickAway();

    public override bool Search(Rect rect, ref string text, string control, string hint, string found) => SearchField.Draw(rect, ref text, control, hint, found);

    public override void SummaryStrip(Rect room, List<Stat> stats)
    {
        summary.Clear();
        for (int i = 0; i < stats.Count; i++)
        {
            Stat stat = stats[i];
            summary.Add(new SummaryStat(Icon(stat.icon), stat.count, stat.color, stat.title, stat.tip));
        }
        CoreWidgets.SummaryStrip(room, summary);
    }

    public override float SideWidth(bool folded, float open) => UIRethemed.Core.SidePanel.Width(folded, open);

    public override bool SidePanel(Rect rect, string title, Texture2D? icon, ref bool folded, out Rect inner)
    {
        return UIRethemed.Core.SidePanel.Begin(rect, title, icon, ref folded, UIRethemed.Core.SidePanel.Side.Left, out inner, out _, out _);
    }

    public override Rect Panel(Rect rect, string title, Texture2D? icon) => CoreWidgets.Panel(rect, title, icon);

    public override Rect Footer(Rect body, out Rect rest) => CoreWidgets.Footer(body, out rest);

    public override int PageTabs(Rect rect, string[] labels, Texture[] icons, string[] tips, int current) => CoreWidgets.PageTabs(rect, labels, icons, tips, current);

    public override void Empty(Rect rect, string text) => CoreWidgets.Empty(rect, text);

    public override Rect BeginScroll(Rect outRect, ref Vector2 scroll, float height) => Theme.BeginScroll(outRect, ref scroll, height);

    public override void EndScroll() => Theme.EndScroll();

    public override void CloseScrolls() => Theme.CloseScrolls();

    public override float ListRow(Rect rect, bool selected, bool odd, Color accent) => CoreWidgets.ListRow(rect, selected, odd, accent);

    public override void HoverFill(Rect rect, int salt)
    {
        float hover = ThemeMotion.Hover(rect, salt, Mouse.IsOver(rect));
        if (hover > 0f)
            Rounded.Fill(rect, new Color(1f, 1f, 1f, 0.05f * hover));
    }

    public override float Card(Rect rect, Color accent) => CoreWidgets.Card(rect, false, accent);

    public override void Portrait(Rect slot, Pawn pawn, Color color) => CoreWidgets.Portrait(slot, pawn, color);

    // Core's slot with no pawn draws only its back and outline; the framing matches its own portraits
    public override void DeadPortrait(Rect slot, Pawn pawn, Color color)
    {
        CoreWidgets.Portrait(slot, null!, color, float.MaxValue, CorePortraitOffset, CorePortraitZoom);
        GrayPortrait.Draw(slot.ContractedBy(2f), pawn, CorePortraitOffset, CorePortraitZoom);
    }

    public override void DrawIcon(Rect rect, Texture? icon, Color color) => CoreWidgets.DrawIcon(rect, icon, color);

    public override void DrawGameIcon(Rect rect, Texture icon) => CoreWidgets.DrawIcon(rect, icon);

    public override void Fill(Rect rect, Color color) => Rounded.Fill(rect, color);

    public override void Divider(float x, float y, float width) => Theme.Divider(x, y, width);

    public override void Bar(Rect rect, float percent, Color fill) => Theme.Bar(rect, percent, fill);

    public override void Label(Rect rect, string text, TextAnchor anchor, Color color, GameFont font = GameFont.Small) => Theme.Label(rect, text, anchor, color, font);

    public override void LabelTruncated(Rect rect, string text, TextAnchor anchor, Color color, GameFont font = GameFont.Small) => Theme.LabelTruncated(rect, text, anchor, color, font);

    public override float TextWidth(string text) => CoreWidgets.Width(text);

    public override void StatLine(ref float y, float x, float width, Texture? icon, string label, string value, Color? valueColor = null, Func<string>? tooltip = null)
    {
        Theme.StatLine(ref y, x, width, icon, label, value, valueColor, tooltip: tooltip);
    }

    public override void Tip(Rect rect, string title, string? body = null) => CoreWidgets.Tip(rect, title, body);

    public override void Wrapped(ref float y, float x, float width, string text, Color color) => CoreWidgets.Wrapped(ref y, x, width, text, color);

    public override void Section(ref float y, float x, float width, string title) => CoreWidgets.Section(ref y, x, width, title);

    public override bool Button(Rect rect, string label, Texture2D? icon, Color accent, bool enabled = true, string? tip = null, string? tipTitle = null, bool on = false, bool raised = false)
    {
        return CoreWidgets.Button(rect, label, icon, accent, enabled, tip, GameFont.Small, tipTitle, on, raised);
    }

    public override float ButtonWidth(string label, bool icon) => CoreWidgets.ButtonWidth(label, icon);

    public override bool? Tick(Rect box, object group, bool value, Color accent) => CoreWidgets.Tick(box, group, value, accent);

    public override void OpenChoices(string title, Texture2D? icon, Func<List<Choice>> read, Rect under)
    {
        Find.WindowStack.Add(new ChoiceMenu(title, icon, () => Sections(read()), under));
    }

    private static List<ChoiceSection> Sections(List<Choice> choices)
    {
        ChoiceSection section = new();
        for (int i = 0; i < choices.Count; i++)
        {
            Choice choice = choices[i];
            section.items.Add(new ChoiceItem
            {
                label = choice.label,
                count = choice.count,
                on = choice.on,
                search = choice.search,
                action = choice.action,
            });
        }
        return new List<ChoiceSection> { section };
    }

    public override Rect PopupFrame(Rect inRect, Texture2D? icon, string name, bool dialog, Action close, float age)
    {
        Rect bar = new(inRect.x, inRect.y, inRect.width, dialog ? 40f : 36f);
        Rounded.BeginBatch();
        try
        {
            Rounded.WindowBackground(inRect);
            Rounded.Fill(bar, Theme.TitleBarFill, Corners.Top);
        }
        finally
        {
            Rounded.EndBatch();
        }
        Faces.FadingHex(bar, Theme.TitleAccent, Theme.TitleBarFill, 1f, 0.6f);
        CoreWidgets.Accent(bar, Theme.TitleAccent, age);
        Rounded.WindowBorder(inRect);
        float iconSize = dialog ? 24f : 20f;
        float x = bar.x + 10f;
        if (icon != null)
        {
            CoreWidgets.DrawIcon(new Rect(x, Mathf.Round(bar.center.y - iconSize / 2f), iconSize, iconSize), icon);
            x += iconSize + 8f;
        }
        float right = CoreWidgets.HeaderButtons(bar, close);
        CoreWidgets.Line(new Rect(x, bar.y, right - 4f - x, bar.height), name, Color.white, dialog ? GameFont.Medium : GameFont.Small);
        return new Rect(inRect.x + 8f, bar.yMax + 8f, inRect.width - 16f, inRect.yMax - bar.yMax - 16f);
    }

    public override void DrawSettings(Rect rect)
    {
        CoreSettingsPage.Draw(rect);
        SettingsCards.ThemeButton(rect, ColonyHistoryMod.Instance!.SettingsCategory());
    }
}
