using ColonyHistory.Endings;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(ChoiceLetter), nameof(ChoiceLetter.OpenLetter))]
public static class Patch_ChoiceLetter_OpenLetter
{
    public static bool Prefix(ChoiceLetter __instance)
    {
        if (!EndingController.ShouldIntercept(__instance))
            return true;
        EndingController.ShowGameOver(__instance, delay: false);
        return false;
    }
}
