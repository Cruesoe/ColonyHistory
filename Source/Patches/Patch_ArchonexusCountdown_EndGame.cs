using System;
using ColonyHistory.Endings;
using HarmonyLib;
using RimWorld;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(ArchonexusCountdown), "EndGame")]
public static class Patch_ArchonexusCountdown_EndGame
{
    public static void Prefix()
    {
        EndingContext.Begin(EndingKind.Archonexus);
    }

    public static Exception? Finalizer(Exception? __exception)
    {
        EndingContext.End();
        return __exception;
    }
}
