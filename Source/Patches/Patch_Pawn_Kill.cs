using HarmonyLib;
using Verse;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
public static class Patch_Pawn_Kill
{
    public static void Prefix(Pawn __instance, out bool __state)
    {
        __state = HistoryPawns.Recording && !__instance.Dead && HistoryPawns.IsColonyMember(__instance);
    }

    public static void Postfix(Pawn __instance, DamageInfo? dinfo, Hediff? exactCulprit, bool __state)
    {
        if (!__state || !__instance.Dead)
            return;
        string? cause = exactCulprit != null ? exactCulprit.LabelBaseCap : dinfo?.Def?.LabelCap.ToString();
        if (cause.NullOrEmpty())
            cause = HistoryPawns.CauseOfDeath(__instance);
        HistoryEntry entry = new(HistoryCategory.Death, null, Find.TickManager.TicksGame) { detail = cause };
        ColonyHistoryRecord.Record(entry.WithPawn(__instance));
    }
}
