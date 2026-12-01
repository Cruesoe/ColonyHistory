using UnityEngine;

namespace ColonyHistory.Endings;

// A quadrum heading, or one moment under it
public class BookLine
{
    public bool header;
    public string text = "";
    public string day = "";
    public string tip = "";
    public HistoryEntry? entry;
    public Color ink;
    public Color mark;
}
