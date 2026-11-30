using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ColonyHistory.Patches;

// Marks the pawn while Banish runs, so the faction change inside it is recorded as a banishment
[HarmonyPatch(typeof(PawnBanishUtility), nameof(PawnBanishUtility.Banish), new Type[] { typeof(Pawn), typeof(PlanetTile), typeof(bool) })]
public static class Patch_PawnBanishUtility_Banish
{
    private static readonly HashSet<Pawn> banishing = new();

    public static bool IsBanishing(Pawn pawn) => banishing.Contains(pawn);

    public static void Prefix(Pawn pawn, out bool __state)
    {
        __state = pawn != null && banishing.Add(pawn);
    }

    public static Exception? Finalizer(Exception? __exception, Pawn pawn, bool __state)
    {
        if (__state)
            banishing.Remove(pawn);
        return __exception;
    }
}
