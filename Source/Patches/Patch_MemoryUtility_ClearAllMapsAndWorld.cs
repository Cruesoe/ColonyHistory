using ColonyHistory.Endings;
using ColonyHistory.Views;
using HarmonyLib;
using Verse.Profile;

namespace ColonyHistory.Patches;

// Runs whenever a game is left, so nothing from it outlives it
[HarmonyPatch(typeof(MemoryUtility), nameof(MemoryUtility.ClearAllMapsAndWorld))]
public static class Patch_MemoryUtility_ClearAllMapsAndWorld
{
    public static void Postfix()
    {
        ColonyHistoryRecord.ClearCache();
        HistoryView.Clear();
        EntryText.Clear();
        HistoryDates.Clear();
        EndingController.Clear();
    }
}
