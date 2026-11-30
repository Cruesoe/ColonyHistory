using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(KidnappedPawnsTracker), nameof(KidnappedPawnsTracker.Kidnap))]
public static class Patch_KidnappedPawnsTracker_Kidnap
{
    public static void Prefix(Pawn pawn, out bool __state)
    {
        __state = HistoryPawns.Recording && HistoryPawns.IsColonyMember(pawn);
    }

    public static void Postfix(KidnappedPawnsTracker __instance, Pawn pawn, Pawn? kidnapper, bool __state)
    {
        if (!__state || !__instance.KidnappedPawnsListForReading.Contains(pawn))
            return;
        HistoryEntry entry = new(HistoryCategory.Departure, DepartureKind.Kidnapped, Find.TickManager.TicksGame)
        {
            detail = kidnapper?.Faction?.Name,
        };
        ColonyHistoryRecord.Record(entry.WithPawn(pawn));
    }
}
