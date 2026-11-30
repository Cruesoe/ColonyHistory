using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(Pawn_RelationsTracker), nameof(Pawn_RelationsTracker.AddDirectRelation))]
public static class Patch_Pawn_RelationsTracker_AddDirectRelation
{
    public static void Prefix(Pawn_RelationsTracker __instance, Pawn ___pawn, PawnRelationDef def, Pawn otherPawn, out bool __state)
    {
        __state = HistoryPawns.Recording && Tracked(def) && otherPawn != null
            && !__instance.DirectRelationExists(def, otherPawn)
            && (HistoryPawns.IsColonyMember(___pawn) || HistoryPawns.IsColonyMember(otherPawn));
    }

    public static void Postfix(Pawn_RelationsTracker __instance, Pawn ___pawn, PawnRelationDef def, Pawn otherPawn, bool __state)
    {
        if (!__state || !__instance.DirectRelationExists(def, otherPawn))
            return;
        HistoryEntry entry = new(HistoryCategory.Relationship, def.defName, Find.TickManager.TicksGame);
        ColonyHistoryRecord.Record(entry.WithPawn(___pawn).WithPawn(otherPawn));
    }

    private static bool Tracked(PawnRelationDef def)
    {
        return def == PawnRelationDefOf.Spouse || def == PawnRelationDefOf.Fiance || def == PawnRelationDefOf.Bond;
    }
}
