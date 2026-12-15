using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyHistory;

// A dead colonist as they looked alive: standing, unrotted, in grayscale
[StaticConstructorOnStartup]
public static class GrayPortrait
{
    private static readonly Color Tint = new(0.85f, 0.85f, 0.85f);
    // Session lifetime, made on first draw
    private static Material? material;

    // True only while one of these portraits renders
    public static bool Rendering { get; private set; }

    public static void Draw(Rect rect, Pawn pawn, Vector3 cameraOffset, float zoom)
    {
        if (Event.current.type != EventType.Repaint || rect.width <= 0f || rect.height <= 0f)
            return;
        RenderTexture texture;
        Rendering = true;
        try
        {
            texture = PortraitsCache.Get(pawn, rect.size, Rot4.South, cameraOffset, zoom, healthStateOverride: PawnHealthState.Mobile);
        }
        finally
        {
            Rendering = false;
        }
        material ??= MaterialPool.MatFrom(new MaterialRequest { shader = ShaderDatabase.GrayscaleGUI, color = Tint, maskTex = Texture2D.redTexture });
        GenUI.DrawTextureWithMaterial(rect, texture, material);
    }
}
