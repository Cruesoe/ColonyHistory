using HarmonyLib;
using Verse;

namespace ColonyHistory;

public class ColonyHistoryMod : Mod
{
    public ColonyHistoryMod(ModContentPack content) : base(content)
    {
        new Harmony("cruesoe.colonyhistory").PatchAll(typeof(ColonyHistoryMod).Assembly);
    }
}
