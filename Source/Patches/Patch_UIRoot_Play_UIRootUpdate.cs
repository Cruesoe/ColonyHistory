using ColonyHistory.Endings;
using HarmonyLib;
using RimWorld;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(UIRoot_Play), nameof(UIRoot_Play.UIRootUpdate))]
public static class Patch_UIRoot_Play_UIRootUpdate
{
    public static void Postfix()
    {
        EndingController.TickRealtime();
    }
}
