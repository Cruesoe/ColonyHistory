using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(MapParent), nameof(MapParent.Abandon))]
public static class Patch_MapParent_Abandon
{
    public static void Prefix(MapParent __instance, out string? __state)
    {
        bool playerSettlement = __instance is Settlement && __instance.Faction != null && __instance.Faction == Faction.OfPlayerSilentFail;
        __state = HistoryPawns.Recording && playerSettlement ? __instance.LabelCap : null;
    }

    public static void Postfix(bool wasGravshipLaunch, string? __state)
    {
        if (__state == null)
            return;
        string kind = wasGravshipLaunch ? SettlementKind.LeftByGravship : SettlementKind.Abandoned;
        ColonyHistoryRecord.Record(new HistoryEntry(HistoryCategory.Settlement, kind, Find.TickManager.TicksGame) { label = __state });
    }
}
