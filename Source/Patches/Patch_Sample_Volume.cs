using System;
using ColonyHistory.Endings;
using HarmonyLib;
using Verse.Sound;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(Sample), "Volume", MethodType.Getter)]
public static class Patch_Sample_Volume
{
    public static void Postfix(Sample __instance, ref float __result)
    {
        if (EndingAudio.Volume >= 0.999f || __result <= 0f)
            return;
        try
        {
            if (__instance.IsAmbient)
                __result *= EndingAudio.Volume;
        }
        catch (Exception)
        {
            // A torn-down sample can fail its ambient check; its volume is left alone
        }
    }
}
