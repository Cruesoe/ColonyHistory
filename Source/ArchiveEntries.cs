using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ColonyHistory;

public static class ArchiveEntries
{
    public static HistoryEntry From(IArchivable archivable)
    {
        HistoryCategory category = archivable is Message ? HistoryCategory.Message : HistoryCategory.Letter;
        string? kind = archivable switch
        {
            Letter letter => letter.def?.defName,
            Message message => message.def?.defName,
            _ => null,
        };
        string label = archivable.ArchivedLabel;
        string tooltip = archivable.ArchivedTooltip;
        HistoryEntry entry = new(category, kind, archivable.CreatedTicksGame)
        {
            label = label,
            text = tooltip == label ? null : tooltip,
        };
        LookTargets? targets = archivable.LookTargets;
        if (targets?.targets != null)
        {
            foreach (GlobalTargetInfo target in targets.targets)
            {
                if (target.Thing is Pawn pawn && pawn.RaceProps.Humanlike)
                    entry.WithPawn(pawn);
            }
        }
        return entry;
    }
}
