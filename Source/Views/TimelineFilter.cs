using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyHistory.Views;

public class TimelineFilter
{
    public readonly HashSet<HistoryCategory> hidden = new();
    public string? pawnId;
    public string pawnName = "";
    public EraSpan? era;
    public string search = "";
    public bool newestFirst = true;

    public bool Shows(HistoryEntry entry, EntryText text, string needle)
    {
        if (hidden.Contains(entry.category))
            return false;
        if (pawnId != null && !entry.pawnIds.Contains(pawnId))
            return false;
        if (era != null && (!entry.Dated || !era.Contains(entry.tick)))
            return false;
        return needle.Length == 0 || text.search.Contains(needle);
    }
}
