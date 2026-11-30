using System;
using ColonyHistory.Endings;
using HarmonyLib;
using RimWorld.Utility;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(VoidAwakeningUtility), nameof(VoidAwakeningUtility.EmbraceTheVoid))]
public static class Patch_VoidAwakeningUtility_EmbraceTheVoid
{
    public static void Prefix()
    {
        EndingContext.Begin(EndingKind.VoidEmbraced);
    }

    public static Exception? Finalizer(Exception? __exception)
    {
        EndingContext.End();
        return __exception;
    }
}
