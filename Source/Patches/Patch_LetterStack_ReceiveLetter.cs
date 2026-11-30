using System;
using ColonyHistory.Endings;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(LetterStack), nameof(LetterStack.ReceiveLetter), typeof(Letter), typeof(string), typeof(int), typeof(bool))]
public static class Patch_LetterStack_ReceiveLetter
{
    public static void Postfix(Letter let)
    {
        if (!EndingController.IsGameOverLetter(let))
            return;
        try
        {
            EndingController.ColonyLost(let as ChoiceLetter);
        }
        catch (Exception exception)
        {
            Log.Error("[Colony History] Could not open the game-over screen.\n" + exception);
        }
    }
}
