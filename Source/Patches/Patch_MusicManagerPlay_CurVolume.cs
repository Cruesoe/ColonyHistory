using ColonyHistory.Endings;
using HarmonyLib;
using RimWorld;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(MusicManagerPlay), "CurVolume", MethodType.Getter)]
public static class Patch_MusicManagerPlay_CurVolume
{
    public static void Postfix(ref float __result)
    {
        if (EndingAudio.Volume < 0.999f)
            __result *= EndingAudio.Volume;
    }
}
