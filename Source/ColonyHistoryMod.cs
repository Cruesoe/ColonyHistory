using HarmonyLib;
using UIRethemed.Core;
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
        SettingsPage.Draw(inRect);
        SettingsCards.ThemeButton(inRect, SettingsCategory());
        Theme.Reset();
    }
}
