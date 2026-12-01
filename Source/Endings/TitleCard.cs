using UnityEngine;
using Verse;

namespace ColonyHistory.Endings;

public static class TitleCard
{
    public static void Draw(Rect screen, EndingSnapshot snapshot, string hint)
    {
        Color bright = snapshot.victory ? BookInk.Gold : BookInk.Ash;
        Color dim = snapshot.victory ? new Color(0.7f, 0.58f, 0.34f) : BookInk.AshDim;
        float cx = screen.center.x;
        float y = Mathf.Round(screen.center.y - 200f);
        BookInk.Label(new Rect(cx - 450f, y, 900f, 32f), snapshot.kicker, TextAnchor.MiddleCenter, dim, GameFont.Medium);
        BookInk.Ornament(cx, y + 46f, 360f, dim);
        float width = Mathf.Min(1280f, screen.width - 80f);
        BookInk.Big(new Rect(cx - width / 2f, y + 60f, width, 112f), snapshot.heading, 3.2f, bright);
        BookInk.Ornament(cx, y + 186f, 560f, dim);
        BookInk.Label(new Rect(cx - 450f, y + 202f, 900f, 36f), snapshot.colonyName, TextAnchor.MiddleCenter, Color.white, GameFont.Medium);
        BookInk.Label(new Rect(cx - 450f, y + 238f, 900f, 30f), snapshot.span, TextAnchor.MiddleCenter, dim, GameFont.Medium);
        if (!snapshot.subtitle.NullOrEmpty())
            BookInk.Wrapped(new Rect(cx - 380f, y + 286f, 760f, 160f), snapshot.subtitle, TextAnchor.UpperCenter, BookInk.AshDim);
        if (!hint.NullOrEmpty())
            BookInk.Label(new Rect(cx - 300f, screen.yMax - 80f, 600f, 30f), hint, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.35f));
    }
}
