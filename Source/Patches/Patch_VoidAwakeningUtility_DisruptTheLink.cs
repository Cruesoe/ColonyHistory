using System;
using ColonyHistory.Endings;
using HarmonyLib;
using RimWorld.Utility;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(VoidAwakeningUtility), nameof(VoidAwakeningUtility.DisruptTheLink))]
public static class Patch_VoidAwakeningUtility_DisruptTheLink
{
    public static void Prefix()
    {
        EndingContext.Begin(EndingKind.VoidDisrupted);
    }

    public static Exception? Finalizer(Exception? __exception)
    {
        EndingContext.End();
        return __exception;
    }
}
