using HarmonyLib;
using Verse;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(PawnRenderer), nameof(PawnRenderer.CurRotDrawMode), MethodType.Getter)]
public static class Patch_PawnRenderer_CurRotDrawMode
{
    public static bool Prefix(ref RotDrawMode __result)
    {
        if (!GrayPortrait.Rendering)
            return true;
        __result = RotDrawMode.Fresh;
        return false;
    }
}
