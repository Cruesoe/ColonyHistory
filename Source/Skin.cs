using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyHistory;

// The vanilla look; the UI Rethemed add-on replaces Current with its own skin when Core is active
public class Skin
{
    public const float FooterHeight = 34f;
    public const float FooterButtonWidth = 160f;
    public const float ScrollBarRoom = 22f;
    private const float HeadHeight = 30f;
    private const float ScrollBar = 16f;

    private static readonly Skin Vanilla = new();
    private static readonly Color Faint = new(1f, 1f, 1f, 0.35f);
    private static readonly Color Yellow = new(1f, 0.85f, 0.4f);
    private static readonly Color Red = new(0.9f, 0.4f, 0.35f);
    private static readonly Color GreenText = new(0.5f, 0.85f, 0.5f);
    private static readonly Color BarTrack = new(1f, 1f, 1f, 0.08f);
    private static readonly Color HoverTint = new(1f, 1f, 1f, 0.05f);

    public static Skin Current { get; private set; } = Vanilla;

    public static bool Themed => Current != Vanilla;

    // Run lifetime: clicks queued while drawing, run once the draw ends
    private readonly List<Action> later = new();
    // Session lifetime: truncated labels keyed by their full text
    private readonly Dictionary<string, string> truncated = new();
    private int openScrolls;

    public static void Use(Skin skin) => Current = skin;

    public static void FallBack(Exception? cause)
    {
        if (Current == Vanilla)
            return;
        Current = Vanilla;
        Views.HistoryView.SetDirty();
        Log.Warning("[Colony History] UI Rethemed look failed; using the vanilla look for this session." + (cause == null ? "" : " " + cause));
    }

    public virtual Color TextBright => Color.white;
    public virtual Color TextDim => Color.gray;
    public virtual Color TextFaint => Faint;
    public virtual Color TextYellow => Yellow;
    public virtual Color TextRed => Red;
    public virtual Color TextGreen => GreenText;
    public virtual Color Gray => Color.white;
    public virtual Color Green => GreenText;
    public virtual Color RedAccent => Red;
    public virtual Color Blue => new(0.45f, 0.65f, 1f);
    public virtual float Now => Time.realtimeSinceStartup;
    public virtual bool Animates => false;
    public virtual float TabHeight => 32f;

    public virtual Texture2D? Icon(string name) => null;

    public virtual Color CategoryColor(HistoryCategory category) => category switch
    {
        HistoryCategory.Research => new Color(0.45f, 0.65f, 1f),
        HistoryCategory.Era => Yellow,
        HistoryCategory.Death => Red,
        HistoryCategory.Arrival => GreenText,
        HistoryCategory.Departure => new Color(0.82f, 0.54f, 0.23f),
        HistoryCategory.Relationship => new Color(0.84f, 0.42f, 0.63f),
        HistoryCategory.Settlement => new Color(0.44f, 0.7f, 0.66f),
        HistoryCategory.Raid => new Color(0.75f, 0.34f, 0.23f),
        HistoryCategory.Milestone => new Color(0.79f, 0.64f, 0.15f),
        HistoryCategory.Ending => new Color(0.9f, 0.8f, 0.55f),
        _ => new Color(0.75f, 0.75f, 0.75f),
    };

    public virtual Color TechColor(TechLevel level) => level switch
    {
        TechLevel.Animal or TechLevel.Neolithic => new Color(0.62f, 0.47f, 0.31f),
        TechLevel.Medieval => new Color(0.6f, 0.6f, 0.45f),
        TechLevel.Industrial => new Color(0.45f, 0.58f, 0.7f),
        TechLevel.Spacer => new Color(0.35f, 0.7f, 0.85f),
        TechLevel.Ultra => new Color(0.6f, 0.5f, 0.9f),
        TechLevel.Archotech => new Color(0.9f, 0.75f, 0.35f),
        _ => new Color(0.5f, 0.5f, 0.5f),
    };

    public virtual Color TextOn(Color fill) => fill.r * 0.3f + fill.g * 0.59f + fill.b * 0.11f > 0.55f ? Color.black : Color.white;

    // False when the draw failed and the window should fall back
    public virtual bool Run(string part, Action draw)
    {
        try
        {
            draw();
        }
        finally
        {
            CloseScrolls();
            Reset();
        }
        RunLater();
        return true;
    }

    public virtual bool Failed(string part) => false;

    public virtual void Later(Action action) => later.Add(action);

    protected void RunLater()
    {
        for (int i = 0; i < later.Count; i++)
            later[i]();
        later.Clear();
    }

    public virtual void Reset()
    {
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.UpperLeft;
        Text.WordWrap = true;
        GUI.color = Color.white;
    }

    // True when the skin fades the window's contents itself
    public virtual bool Fade(float alpha) => false;

    public virtual void WindowBackground(Rect rect, bool allCorners = false, float alpha = 1f) => Widgets.DrawWindowBackground(rect);

    // Returns the room left on the title bar
    public virtual Rect TitleBar(Rect bar, Texture2D? icon, string name, float age, Action? close)
    {
        Text.Font = GameFont.Medium;
        Text.Anchor = TextAnchor.MiddleLeft;
        float width = Text.CalcSize(name).x;
        Widgets.Label(new Rect(bar.x + 4f, bar.y, width + 4f, bar.height), name);
        Reset();
        float right = bar.xMax;
        if (close != null)
        {
            Rect closeRect = new(bar.xMax - 22f, bar.y + (bar.height - 18f) / 2f, 18f, 18f);
            if (Widgets.ButtonImage(closeRect, TexButton.CloseXSmall))
                Later(close);
            right = closeRect.x - 8f;
        }
        float x = bar.x + width + 12f;
        return new Rect(x, bar.y, right - x, bar.height);
    }

    // Packs a tool leftwards from right; true when clicked
    public virtual bool TitleTool(Rect bar, ref float right, Texture2D? icon, string title, string tip)
    {
        float width = Text.CalcSize(title).x + 16f;
        Rect rect = new(right - width, bar.y + (bar.height - 28f) / 2f, width, 28f);
        right = rect.x - 4f;
        bool clicked = Widgets.ButtonText(rect, title);
        Tip(rect, title, tip);
        return clicked;
    }

    public virtual void StopSearchOnClickAway()
    {
    }

    // True when the text changed; a click outside or Escape lets go of the keyboard, as the game's search boxes do
    public virtual bool Search(Rect rect, ref string text, string control, string hint, string found)
    {
        Event e = Event.current;
        if (GUI.GetNameOfFocusedControl() == control)
        {
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                UI.UnfocusCurrentControl();
                e.Use();
            }
            else if (e.type == EventType.MouseDown && !rect.Contains(e.mousePosition))
            {
                UI.UnfocusCurrentControl();
            }
        }
        GUI.SetNextControlName(control);
        string next = Widgets.TextField(rect, text);
        bool focused = GUI.GetNameOfFocusedControl() == control;
        if (next.Length == 0 && !focused)
            Label(rect.ContractedBy(6f, 0f), hint, TextAnchor.MiddleLeft, TextFaint);
        if (next == text)
            return false;
        text = next;
        return true;
    }

    public virtual void SummaryStrip(Rect room, List<Stat> stats)
    {
        float x = room.x;
        Text.Anchor = TextAnchor.MiddleLeft;
        for (int i = 0; i < stats.Count; i++)
        {
            Stat stat = stats[i];
            float width = Text.CalcSize(stat.text).x;
            if (x + width > room.xMax)
                break;
            Rect rect = new(x, room.y, width, room.height);
            GUI.color = stat.count > 0 ? stat.color : TextDim;
            Widgets.Label(rect, stat.text);
            Tip(rect, stat.title, stat.tip);
            x += width + 16f;
        }
        Reset();
    }

    public virtual float SideWidth(bool folded, float open) => open;

    // False when folded
    public virtual bool SidePanel(Rect rect, string title, Texture2D? icon, ref bool folded, out Rect inner)
    {
        inner = Panel(rect, title, icon);
        return true;
    }

    // Returns the inner rect below the panel's heading
    public virtual Rect Panel(Rect rect, string title, Texture2D? icon)
    {
        Widgets.DrawMenuSection(rect);
        Rect head = new(rect.x + 8f, rect.y, rect.width - 16f, HeadHeight);
        Label(head, Truncate(title, head.width), TextAnchor.MiddleLeft, TextBright);
        Widgets.DrawLineHorizontal(rect.x + 4f, head.yMax, rect.width - 8f);
        return new Rect(rect.x + 6f, head.yMax + 4f, rect.width - 12f, rect.yMax - head.yMax - 8f);
    }

    public virtual Rect Footer(Rect body, out Rect rest)
    {
        rest = new Rect(body.x, body.y, body.width, body.height - FooterHeight - 8f);
        return new Rect(body.x, body.yMax - FooterHeight, body.width, FooterHeight);
    }

    // Returns the picked page, or -1
    public virtual int PageTabs(Rect rect, string[] labels, Texture[] icons, string[] tips, int current)
    {
        float width = Mathf.Floor((rect.width - (labels.Length - 1) * 4f) / labels.Length);
        int picked = -1;
        for (int i = 0; i < labels.Length; i++)
        {
            Rect tab = new(rect.x + i * (width + 4f), rect.y, width, rect.height);
            if (Widgets.ButtonText(tab, labels[i]) && i != current)
                picked = i;
            if (i == current)
                Widgets.DrawHighlightSelected(tab);
            Tip(tab, labels[i], tips[i]);
        }
        return picked;
    }

    public virtual void Empty(Rect rect, string text)
    {
        GUI.color = TextDim;
        Text.Anchor = TextAnchor.MiddleCenter;
        Widgets.Label(rect.ContractedBy(12f), text);
        Reset();
    }

    public virtual Rect BeginScroll(Rect outRect, ref Vector2 scroll, float height)
    {
        Rect view = new(0f, 0f, outRect.width - ScrollBar, Mathf.Max(height, outRect.height));
        Widgets.BeginScrollView(outRect, ref scroll, view);
        openScrolls++;
        return view;
    }

    public virtual void EndScroll()
    {
        if (openScrolls == 0)
            return;
        openScrolls--;
        Widgets.EndScrollView();
    }

    public virtual void CloseScrolls()
    {
        while (openScrolls > 0)
            EndScroll();
    }

    // Returns how hovered the row is, 0 to 1
    public virtual float ListRow(Rect rect, bool selected, bool odd, Color accent)
    {
        if (odd)
            Widgets.DrawLightHighlight(rect);
        if (selected)
            Widgets.DrawHighlightSelected(rect);
        bool over = Mouse.IsOver(rect);
        if (over)
            Widgets.DrawHighlight(rect);
        return over ? 1f : 0f;
    }

    public virtual void HoverFill(Rect rect, int salt)
    {
        if (Mouse.IsOver(rect))
            Widgets.DrawBoxSolid(rect, HoverTint);
    }

    public virtual float Card(Rect rect, Color accent)
    {
        Widgets.DrawOptionBackground(rect, false);
        return Mouse.IsOver(rect) ? 1f : 0f;
    }

    public virtual void Portrait(Rect slot, Pawn pawn, Color color)
    {
        Widgets.DrawBoxSolid(slot, new Color(0f, 0f, 0f, 0.25f));
        GUI.DrawTexture(slot, PortraitsCache.Get(pawn, slot.size, Rot4.South));
        GUI.color = color;
        Widgets.DrawBox(slot);
        GUI.color = Color.white;
    }

    public virtual void DeadPortrait(Rect slot, Pawn pawn, Color color)
    {
        Widgets.DrawBoxSolid(slot, new Color(0f, 0f, 0f, 0.25f));
        GrayPortrait.Draw(slot, pawn, Vector3.zero, 1f);
        GUI.color = color;
        Widgets.DrawBox(slot);
        GUI.color = Color.white;
    }

    public virtual void DrawIcon(Rect rect, Texture? icon, Color color)
    {
        if (icon == null)
            return;
        GUI.color = color;
        GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit);
        GUI.color = Color.white;
    }

    // Game textures that belong in both looks, such as passion icons
    public virtual void DrawGameIcon(Rect rect, Texture icon) => GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit);

    public virtual void Fill(Rect rect, Color color) => Widgets.DrawBoxSolid(rect, color);

    public virtual void Divider(float x, float y, float width)
    {
        GUI.color = Widgets.SeparatorLineColor;
        Widgets.DrawLineHorizontal(x, y, width);
        GUI.color = Color.white;
    }

    public virtual void Bar(Rect rect, float percent, Color fill)
    {
        Widgets.DrawBoxSolid(rect, BarTrack);
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(percent), rect.height), fill);
    }

    public virtual void Label(Rect rect, string text, TextAnchor anchor, Color color, GameFont font = GameFont.Small)
    {
        Text.Font = font;
        GUI.color = color;
        Text.Anchor = anchor;
        Widgets.Label(rect, text);
        Text.Anchor = TextAnchor.UpperLeft;
        Text.Font = GameFont.Small;
        GUI.color = Color.white;
    }

    public virtual void LabelTruncated(Rect rect, string text, TextAnchor anchor, Color color, GameFont font = GameFont.Small)
    {
        Text.Font = font;
        string shown = Truncate(text, rect.width);
        Label(rect, shown, anchor, color, font);
    }

    protected string Truncate(string text, float width) => text.Truncate(width, truncated);

    public virtual float TextWidth(string text) => Text.CalcSize(text).x;

    public virtual void StatLine(ref float y, float x, float width, Texture? icon, string label, string value, Color? valueColor = null, Func<string>? tooltip = null)
    {
        Rect row = new(x, y, width, 24f);
        float valueWidth = Mathf.Min(Text.CalcSize(value).x + 4f, width * 0.6f);
        LabelTruncated(new Rect(row.x, row.y, row.width - valueWidth - 6f, row.height), label, TextAnchor.MiddleLeft, TextDim);
        LabelTruncated(new Rect(row.xMax - valueWidth, row.y, valueWidth, row.height), value, TextAnchor.MiddleRight, valueColor ?? Color.white);
        if (tooltip != null && Mouse.IsOver(row))
            TooltipHandler.TipRegion(row, tooltip, row.GetHashCode());
        y += 24f;
    }

    public virtual void Tip(Rect rect, string title, string? body = null)
    {
        if (Mouse.IsOver(rect))
            TooltipHandler.TipRegion(rect, body.NullOrEmpty() ? title : body);
    }

    public virtual void Wrapped(ref float y, float x, float width, string text, Color color)
    {
        if (text.NullOrEmpty())
            return;
        float height = Text.CalcHeight(text, width);
        Label(new Rect(x, y, width, height), text, TextAnchor.UpperLeft, color);
        y += height;
    }

    public virtual void Section(ref float y, float x, float width, string title)
    {
        y += 2f;
        Label(new Rect(x, y, width, 24f), title, TextAnchor.MiddleLeft, TextBright);
        y += 24f;
        Divider(x, y, width);
        y += 4f;
    }

    public virtual bool Button(Rect rect, string label, Texture2D? icon, Color accent, bool enabled = true, string? tip = null, string? tipTitle = null, bool on = false, bool raised = false)
    {
        bool clicked = Widgets.ButtonText(rect, label, true, true, enabled);
        if (on)
            Widgets.DrawHighlightSelected(rect);
        if (tip != null)
            Tip(rect, tipTitle ?? label, tip);
        return clicked && enabled;
    }

    public virtual float ButtonWidth(string label, bool icon) => Text.CalcSize(label).x + 16f;

    // Null when the box wasn't clicked
    public virtual bool? Tick(Rect box, object group, bool value, Color accent)
    {
        bool now = value;
        Widgets.Checkbox(box.x, box.y, ref now, box.width);
        return now == value ? null : now;
    }

    public virtual void OpenChoices(string title, Texture2D? icon, Func<List<Choice>> read, Rect under)
    {
        List<Choice> choices = read();
        List<FloatMenuOption> options = new();
        for (int i = 0; i < choices.Count; i++)
        {
            Choice choice = choices[i];
            string label = choice.count == null ? choice.label : choice.label + " (" + choice.count + ")";
            options.Add(new FloatMenuOption(label, choice.action));
        }
        Find.WindowStack.Add(new FloatMenu(options, title));
    }

    // Draws the popup's frame and returns its body
    public virtual Rect PopupFrame(Rect inRect, Texture2D? icon, string name, bool dialog, Action close, float age)
    {
        Widgets.DrawWindowBackground(inRect);
        Rect bar = new(inRect.x + 12f, inRect.y + 8f, inRect.width - 24f, 32f);
        Rect closeRect = new(bar.xMax - 18f, bar.y + 7f, 18f, 18f);
        if (Widgets.ButtonImage(closeRect, TexButton.CloseXSmall))
            Later(close);
        LabelTruncated(new Rect(bar.x, bar.y, closeRect.x - 8f - bar.x, bar.height), name, TextAnchor.MiddleLeft, Color.white, dialog ? GameFont.Medium : GameFont.Small);
        return new Rect(inRect.x + 12f, bar.yMax + 8f, inRect.width - 24f, inRect.yMax - bar.yMax - 20f);
    }

    public virtual void DrawSettings(Rect rect) => SettingsPage.Draw(rect);
}
