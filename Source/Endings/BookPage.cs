using System.Collections.Generic;

namespace ColonyHistory.Endings;

public class BookPage
{
    public BookPageKind kind;
    public string label = "";
    public string number = "";
    public ChronicleYear? year;
    public readonly List<BookLine> lines = new();
    public string more = "";
    public int rosterStart;
    public int rosterCount;
}
