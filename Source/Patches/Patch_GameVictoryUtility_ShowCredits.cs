using ColonyHistory.Endings;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(GameVictoryUtility), nameof(GameVictoryUtility.ShowCredits))]
public static class Patch_GameVictoryUtility_ShowCredits
{
    public static bool Prefix(string victoryText, SongDef endCreditsSong, bool exitToMainMenu, float songStartDelay)
    {
        if (EndingController.PlayingCredits)
            return true;
        return !EndingController.Victory(new PendingCredits(victoryText, endCreditsSong, exitToMainMenu, songStartDelay));
    }
}
