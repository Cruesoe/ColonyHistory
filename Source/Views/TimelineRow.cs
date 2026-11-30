using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyHistory.Views;

public class TimelineRow
{
    public HistoryEntry? entry;
    public string header = "";
    public EraSpan? era;
}
