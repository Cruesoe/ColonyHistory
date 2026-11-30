using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ColonyHistory;

public class EraSpan
{
    public TechLevel level;
    public string label = "";
    public int start;
    public int end;
    public bool current;

    public int Ticks => Math.Max(0, end - start);

    public bool Contains(int tick) => tick >= start && (current ? tick <= end : tick < end);
}
