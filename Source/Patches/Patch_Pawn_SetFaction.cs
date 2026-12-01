using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(Pawn), nameof(Pawn.SetFaction))]
public static class Patch_Pawn_SetFaction
{
    public static void Prefix(Pawn __instance, out bool __state)
    {
        __state = HistoryPawns.IsColonyMember(__instance);
    }

    public static void Postfix(Pawn __instance, Pawn? recruiter, bool __state)
    {
        ColonyHistoryRecord? record = ColonyHistoryRecord.Instance;
        if (!HistoryPawns.Recording || record == null)
            return;
        bool member = HistoryPawns.IsColonyMember(__instance);
        int now = Find.TickManager.TicksGame;
        if (member && !__state)
        {
            record.MarkMember(__instance);
            string kind = recruiter != null ? ArrivalKind.Recruited : HistoryPawns.IsNewborn(__instance, GenDate.TicksPerHour * 2) ? ArrivalKind.Born : ArrivalKind.Joined;
            HistoryEntry entry = new(HistoryCategory.Arrival, kind, now);
            if (recruiter != null)
                entry.detail = HistoryPawns.NameOf(recruiter);
            ColonyHistoryRecord.Record(entry.WithPawn(__instance).WithPawn(recruiter));
        }
        else if (!member && __state && !__instance.Dead)
        {
            string kind = Patch_PawnBanishUtility_Banish.IsBanishing(__instance) ? DepartureKind.Banished : DepartureKind.Left;
            ColonyHistoryRecord.Record(new HistoryEntry(HistoryCategory.Departure, kind, now).WithPawn(__instance));
        }
    }
}
