using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyHistory.Patches;

// Starting, scenario and colony-move research is finished with neither dialog nor letter, so it isn't recorded
[HarmonyPatch(typeof(ResearchManager), nameof(ResearchManager.FinishProject))]
public static class Patch_ResearchManager_FinishProject
{
    public static void Prefix(ResearchProjectDef proj, out bool __state)
    {
        __state = proj != null && !proj.IsFinished;
    }

    public static void Postfix(ResearchProjectDef proj, bool doCompletionDialog, Pawn? researcher, bool doCompletionLetter, bool __state)
    {
        if (!__state || !proj.IsFinished || !(doCompletionDialog || doCompletionLetter))
            return;
        HistoryEntry entry = new(HistoryCategory.Research, proj.defName, Find.TickManager.TicksGame) { label = proj.LabelCap };
        ColonyHistoryRecord.Record(entry.WithPawn(researcher));
    }
}
