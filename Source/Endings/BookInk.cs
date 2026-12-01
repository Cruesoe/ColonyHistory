using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ColonyHistory.Endings;

// The book and title card keep one look in both skins
public static class BookInk
{
    public static readonly Color Paper = new(0.9f, 0.85f, 0.74f);
    public static readonly Color PaperEdge = new(0.74f, 0.67f, 0.55f);
    public static readonly Color Board = new(0.25f, 0.14f, 0.08f);
    public static readonly Color BoardEdge = new(0.13f, 0.07f, 0.04f);
    public static readonly Color Ink = new(0.2f, 0.13f, 0.07f);
    public static readonly Color InkDim = new(0.45f, 0.35f, 0.24f);
    public static readonly Color InkRed = new(0.55f, 0.12f, 0.08f);
    public static readonly Color InkGold = new(0.55f, 0.38f, 0.06f);
    public static readonly Color InkGreen = new(0.22f, 0.4f, 0.16f);
    public static readonly Color Hover = new(0.2f, 0.13f, 0.07f, 0.08f);
    public static readonly Color Ash = new(0.85f, 0.82f, 0.78f);
    public static readonly Color AshDim = new(0.55f, 0.52f, 0.5f);
    public static readonly Color Gold = new(0.95f, 0.8f, 0.45f);
    private static readonly Color Spine = new(0.25f, 0.15f, 0.05f, 1f);

    // Session lifetime, keyed by the full text
    private static readonly Dictionary<string, string> truncated = new();

    public static Color OnPaper(Color category) => new(category.r * 0.6f, category.g * 0.6f, category.b * 0.6f, 1f);

    public static void Label(Rect rect, string text, TextAnchor anchor, Color color, GameFont font = GameFont.Small)
    {
        Text.Font = font;
        Text.Anchor = anchor;
        GUI.color = color;
        Widgets.Label(rect, text);
        GUI.color = Color.white;
        Text.Anchor = TextAnchor.UpperLeft;
        Text.Font = GameFont.Small;
    }

    public static void LabelTruncated(Rect rect, string text, TextAnchor anchor, Color color, GameFont font = GameFont.Small)
    {
        Text.Font = font;
        Label(rect, text.Truncate(rect.width, truncated), anchor, color, font);
    }

    public static float Wrapped(Rect rect, string text, TextAnchor anchor, Color color, GameFont font = GameFont.Small)
    {
        Text.Font = font;
        float height = Mathf.Min(Text.CalcHeight(text, rect.width), rect.height);
        Label(new Rect(rect.x, rect.y, rect.width, height), text, anchor, color, font);
        return height;
    }

    // Large text scaled up, shrunk to fit the rect's width
    public static void Big(Rect rect, string text, float scale, Color color)
    {
        Text.Font = GameFont.Medium;
        float width = Text.CalcSize(text).x;
        Text.Font = GameFont.Small;
        if (width * scale > rect.width)
            scale = Mathf.Max(1f, rect.width / Mathf.Max(width, 1f));
        Matrix4x4 matrix = GUI.matrix;
        Vector2 pivot = rect.center;
        GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), pivot * Prefs.UIScale);
        Rect inner = new(pivot.x - rect.width / scale / 2f, pivot.y - rect.height / scale / 2f, rect.width / scale, rect.height / scale);
        Label(inner, text, TextAnchor.MiddleCenter, color, GameFont.Medium);
        GUI.matrix = matrix;
    }

    // A rule with a diamond at its center
    public static void Ornament(float centerX, float y, float width, Color color)
    {
        float half = width / 2f;
        Widgets.DrawBoxSolid(new Rect(centerX - half, y, half - 9f, 1f), color);
        Widgets.DrawBoxSolid(new Rect(centerX + 9f, y, half - 9f, 1f), color);
        Matrix4x4 matrix = GUI.matrix;
        Vector2 center = new(centerX, y + 0.5f);
        UI.RotateAroundPivot(45f, center);
        Widgets.DrawBoxSolid(new Rect(center.x - 3.5f, center.y - 3.5f, 7f, 7f), color);
        GUI.matrix = matrix;
    }

    public static void Book(Rect left, Rect right)
    {
        Rect pages = new(left.x, left.y, right.xMax - left.x, left.height);
        Rect board = pages.ExpandedBy(16f, 14f);
        Widgets.DrawBoxSolid(board.ExpandedBy(2f), BoardEdge);
        Widgets.DrawBoxSolid(board, Board);
        for (int i = 3; i >= 1; i--)
        {
            Rect edge = pages.ExpandedBy(i * 2f, 0f);
            edge.y += i * 1.5f;
            Widgets.DrawBoxSolid(edge, i % 2 == 1 ? PaperEdge : Paper);
        }
        Widgets.DrawBoxSolid(left, Paper);
        Widgets.DrawBoxSolid(right, Paper);
        float spine = (left.xMax + right.x) / 2f;
        for (int i = 0; i < 14; i++)
        {
            float alpha = 0.22f * (1f - i / 14f);
            Color shade = new(Spine.r, Spine.g, Spine.b, alpha);
            Widgets.DrawBoxSolid(new Rect(spine - (i + 1) * 3f, pages.y, 3f, pages.height), shade);
            Widgets.DrawBoxSolid(new Rect(spine + i * 3f, pages.y, 3f, pages.height), shade);
        }
        Widgets.DrawBoxSolid(new Rect(spine - 0.5f, pages.y, 1f, pages.height), new Color(Spine.r, Spine.g, Spine.b, 0.5f));
    }
}
