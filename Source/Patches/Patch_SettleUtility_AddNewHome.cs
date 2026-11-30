using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(SettleUtility), nameof(SettleUtility.AddNewHome))]
public static class Patch_SettleUtility_AddNewHome
{
    public static void Postfix(Faction faction, Settlement __result)
    {
        if (__result == null || faction == null || !faction.IsPlayer)
            return;
        ColonyHistoryRecord.Record(new HistoryEntry(HistoryCategory.Settlement, SettlementKind.Settled, Find.TickManager.TicksGame) { label = __result.LabelCap });
    }
}
