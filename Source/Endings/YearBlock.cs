using System.Collections.Generic;

namespace ColonyHistory.Endings;

// One year's heading and moments on a page
public class YearBlock
{
    public ChronicleYear year = null!;
    public readonly List<BookLine> lines = new();
    public string more = "";
    public float height;
}
