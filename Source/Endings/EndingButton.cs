using System;
using System.Collections.Generic;
using ColonyHistory.Views;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyHistory.Endings;

public class EndingButton
{
    public string label = "";
    public Texture2D? icon;
    public bool enabled = true;
    public string? tip;
    public bool raised;
    public Action? action;
    public bool keepOpen;
}
