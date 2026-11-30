using System;
using System.Collections.Generic;
using ColonyHistory.Views;
using RimWorld;
using Verse;

namespace ColonyHistory.Endings;

public class StorySkill
{
    public string label = "";
    public int level;
    public Passion passion;
    public bool disabled;
}
