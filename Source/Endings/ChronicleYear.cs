using System.Collections.Generic;

namespace ColonyHistory.Endings;

public class ChronicleYear
{
    public int year;
    public string label = "";
    public string eras = "";
    public string summary = "";
    // Most important first; the page keeps as many as fit
    public readonly List<HistoryEntry> candidates = new();
}
