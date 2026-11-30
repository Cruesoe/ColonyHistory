using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyHistory.Patches;

// Letters, historical messages and archived dialogs all pass through here
[HarmonyPatch(typeof(Archive), nameof(Archive.Add))]
public static class Patch_Archive_Add
{
    public static void Postfix(IArchivable archivable, bool __result)
    {
        ColonyHistoryRecord? record = ColonyHistoryRecord.Instance;
        if (__result && record != null)
            record.EntriesForReading.Add(ArchiveEntries.From(archivable));
    }
}
