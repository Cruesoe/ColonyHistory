using System;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace ColonyHistory;

public class ColonyHistoryMod : Mod
{
    public static ColonyHistoryMod? Instance { get; private set; }
    public static ColonyHistorySettings Settings { get; private set; } = null!;

    public ColonyHistoryMod(ModContentPack content) : base(content)
    {
        Instance = this;
        Settings = GetSettings<ColonyHistorySettings>();
        new Harmony("cruesoe.colonyhistory").PatchAll(typeof(ColonyHistoryMod).Assembly);
    }

    public override string SettingsCategory() => Content.Name;

    public override void DoSettingsWindowContents(Rect inRect)
    {
        try
        {
            Skin.Current.DrawSettings(inRect);
        }
        catch (Exception ex) when (Skin.Themed)
        {
            Skin.FallBack(ex);
        }
        Skin.Current.Reset();
    }
}
