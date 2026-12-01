using System.Collections.Generic;

namespace ColonyHistory.Endings;

public class BookPage
{
    public BookPageKind kind;
    public string label = "";
    public string number = "";
    public readonly List<YearBlock> years = new();
    public int rosterStart;
    public int rosterCount;
}
