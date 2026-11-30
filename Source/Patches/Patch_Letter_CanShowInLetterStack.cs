using ColonyHistory.Endings;
using HarmonyLib;
using Verse;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(Letter), nameof(Letter.CanShowInLetterStack), MethodType.Getter)]
public static class Patch_Letter_CanShowInLetterStack
{
    public static void Postfix(Letter __instance, ref bool __result)
    {
        // ReceiveLetter checks this before adding the letter, so the icon is hidden only once it is on the stack
        if (__result && EndingController.ShouldIntercept(__instance) && Find.LetterStack.LettersListForReading.Contains(__instance))
            __result = false;
    }
}
