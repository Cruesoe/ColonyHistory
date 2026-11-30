using System;
using ColonyHistory.Endings;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(ShipCountdown), "CountdownEnded")]
public static class Patch_ShipCountdown_CountdownEnded
{
    public static void Prefix(Building? ___shipRoot)
    {
        EndingContext.ShipCountdownEnded(___shipRoot != null);
    }

    public static Exception? Finalizer(Exception? __exception)
    {
        EndingContext.End();
        return __exception;
    }
}
