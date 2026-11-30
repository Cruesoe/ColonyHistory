using System;
using ColonyHistory.Endings;
using HarmonyLib;
using RimWorld;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(CompCerebrexCore), "DeactivateCore")]
public static class Patch_CompCerebrexCore_DeactivateCore
{
    public static void Prefix(bool scavenging)
    {
        EndingContext.Begin(scavenging ? EndingKind.CerebrexScavenged : EndingKind.CerebrexDestroyed);
    }

    public static Exception? Finalizer(Exception? __exception)
    {
        EndingContext.End();
        return __exception;
    }
}
