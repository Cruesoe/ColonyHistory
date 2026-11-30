using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(IncidentWorker_RaidEnemy), "TryExecuteWorker")]
public static class Patch_IncidentWorker_RaidEnemy_TryExecuteWorker
{
    public static void Postfix(IncidentParms parms, bool __result)
    {
        if (!__result || parms.target is not Map map || !map.IsPlayerHome)
            return;
        HistoryEntry entry = new(HistoryCategory.Raid, parms.faction?.def?.defName, Find.TickManager.TicksGame)
        {
            label = parms.faction?.Name,
            detail = map.Parent?.LabelCap,
            value = parms.points,
        };
        ColonyHistoryRecord.Record(entry);
    }
}
