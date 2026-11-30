using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ColonyHistory.Views;

public static class EntryActions
{
    // In play, opens the archived letter if the game still has it or jumps to the entry's pawn or settlement; otherwise shows the saved text
    public static void Open(HistoryEntry entry, bool inPlay)
    {
        if (inPlay && entry.category is HistoryCategory.Letter or HistoryCategory.Message)
        {
            IArchivable? archived = FindArchived(entry);
            if (archived != null)
            {
                archived.OpenArchived();
                return;
            }
        }
        if (inPlay && TryJump(entry))
            return;
        Find.WindowStack.Add(new Dialog_EntryText(entry));
    }

    private static bool TryJump(HistoryEntry entry)
    {
        GlobalTargetInfo target = FindTarget(entry);
        if (!target.IsValid)
            return false;
        Find.MainTabsRoot.EscapeCurrentTab(playSound: false);
        CameraJumper.TryJumpAndSelect(target);
        return true;
    }

    private static GlobalTargetInfo FindTarget(HistoryEntry entry)
    {
        if (entry.category == HistoryCategory.Settlement && entry.label != null)
        {
            List<Settlement> settlements = Find.WorldObjects.Settlements;
            for (int i = 0; i < settlements.Count; i++)
            {
                if (settlements[i].Faction == Faction.OfPlayerSilentFail && settlements[i].LabelCap == entry.label)
                    return settlements[i];
            }
            return GlobalTargetInfo.Invalid;
        }
        for (int i = 0; i < entry.pawnIds.Count; i++)
        {
            Pawn? pawn = FindPawn(entry.pawnIds[i]);
            if (pawn == null)
                continue;
            if (pawn.Spawned || pawn.IsCaravanMember())
                return pawn;
            if (pawn.Corpse is { Spawned: true } corpse)
                return corpse;
        }
        return GlobalTargetInfo.Invalid;
    }

    public static Pawn? FindPawn(string id)
    {
        List<Pawn> pawns = PawnsFinder.All_AliveOrDead;
        for (int i = 0; i < pawns.Count; i++)
        {
            if (pawns[i].ThingID == id)
                return pawns[i];
        }
        return null;
    }

    private static IArchivable? FindArchived(HistoryEntry entry)
    {
        List<IArchivable> archived = Find.Archive.ArchivablesListForReading;
        for (int i = archived.Count - 1; i >= 0; i--)
        {
            if (archived[i].CreatedTicksGame == entry.tick && archived[i].ArchivedLabel == entry.label)
                return archived[i];
        }
        return null;
    }
}
