using ColonyHistory.Endings;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyHistory.Patches;

[HarmonyPatch(typeof(QuestPart_EndGame), nameof(QuestPart_EndGame.Notify_QuestSignalReceived))]
public static class Patch_QuestPart_EndGame_Notify_QuestSignalReceived
{
    private const string RoyalAscentQuest = "EndGame_RoyalAscent";

    public static void Prefix(QuestPart_EndGame __instance, Signal signal)
    {
        if (signal.tag != __instance.inSignal || ShipCountdown.CountingDown)
            return;
        string kind = __instance.quest?.root?.defName == RoyalAscentQuest ? EndingKind.RoyalAscent : EndingKind.Ship;
        EndingContext.QuestCountdown(kind);
    }
}
