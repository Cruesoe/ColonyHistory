using System;
using System.Collections.Generic;
using System.Linq;
using ColonyHistory.Views;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyHistory.Endings;

public class EndingStat
{
    public Texture2D icon = null!;
    public string label = "";
    public string value = "";
    public string tip = "";
}
