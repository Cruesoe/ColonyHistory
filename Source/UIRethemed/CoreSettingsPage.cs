using System;
using System.Collections.Generic;
using ColonyHistory;
using ColonyHistory.Views;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace ColonyHistoryUIRethemed;

[StaticConstructorOnStartup]
public static class CoreSettingsPage
{
    private const string WindowKey = "Window";
    private const string EndingsKey = "Endings";
    private const float Gap = 12f;

    private static readonly Texture2D WindowTex = CoreWidgets.Icon("frame-corners");
    private static readonly TabSize tabSize = new(new FloatRange(0.7f, 1.3f), new FloatRange(0.8f, 1.2f), true, true);
    // Every card starts open; a player's collapse lasts for the session
    private static readonly HashSet<string> open = new() { WindowKey, EndingsKey };
    private static readonly SettingsCards cards = new("ColonyHistory", () => open);
    private static readonly Func<float, float, float> leftCards = LeftCards;
    private static readonly Func<float, float, float> rightCards = RightCards;
    private static readonly Action<Listing_Standard> windowCard = WindowCard;
    private static readonly Action<Listing_Standard> endingsCard = EndingsCard;

    // Session lifetime, from translations only
    private static readonly string tabName = "ColonyHistory_Settings_TabName".Translate();
    private static readonly string windowTitle = "ColonyHistory_Settings_Window".Translate();
    private static readonly string endingsTitle = "ColonyHistory_Settings_Endings".Translate();
    private static readonly string gameOverLabel = "ColonyHistory_Settings_GameOver".Translate();
    private static readonly string gameOverTip = "ColonyHistory_Settings_GameOverTip".Translate();
    private static readonly string victoryLabel = "ColonyHistory_Settings_Victory".Translate();
    private static readonly string victoryTip = "ColonyHistory_Settings_VictoryTip".Translate();
    private static readonly string resetLabel = "ColonyHistory_Settings_Reset".Translate();
    private static readonly string resetTip = "ColonyHistory_Settings_ResetTip".Translate();
    private static readonly string resetNothing = "ColonyHistory_Settings_ResetNothing".Translate();
    private static readonly string bothOn = "ColonyHistory_Settings_EndingsBoth".Translate();
    private static readonly string gameOverOnly = "ColonyHistory_Settings_EndingsGameOver".Translate();
    private static readonly string victoryOnly = "ColonyHistory_Settings_EndingsVictory".Translate();
    private static readonly string neither = "ColonyHistory_Settings_EndingsNeither".Translate();

    private static Vector2 leftScroll;
    private static float leftHeight;
    private static Vector2 rightScroll;
    private static float rightHeight;
    // The window card's summary, rebuilt when the size settings change
    private static string sizeSummary = "";
    private static (bool, float, bool, float) sizeKey;

    private static ColonyHistorySettings Settings => ColonyHistoryMod.Settings;

    public static void Draw(Rect rect)
    {
        float half = Mathf.Floor((rect.width - Gap) / 2f);
        try
        {
            leftHeight = cards.Column(new Rect(rect.x, rect.y, half, rect.height), ref leftScroll, leftHeight, leftCards);
            rightHeight = cards.Column(new Rect(rect.xMax - half, rect.y, half, rect.height), ref rightScroll, rightHeight, rightCards);
        }
        finally
        {
            Theme.CloseScrolls();
            Theme.Reset();
        }
        cards.Finish();
    }

    private static float LeftCards(float y, float width) => cards.Card(y, width, WindowKey, WindowTex, windowTitle, SizeSummary(), windowCard);

    private static string SizeSummary()
    {
        WindowSize size = Settings.size;
        (bool, float, bool, float) key = (size.fitWidth, size.widthScale, size.fitHeight, size.heightScale);
        if (sizeSummary.Length == 0 || key != sizeKey)
        {
            sizeKey = key;
            Mirror(size);
            sizeSummary = tabSize.Summary;
        }
        return sizeSummary;
    }

    private static float RightCards(float y, float width) => cards.Card(y, width, EndingsKey, HistoryLooks.VictoryTex, endingsTitle, EndingsSummary(), endingsCard);

    private static string EndingsSummary() => Settings.gameOverScreen
        ? Settings.victoryScreen ? bothOn : gameOverOnly
        : Settings.victoryScreen ? victoryOnly : neither;

    private static void WindowCard(Listing_Standard listing)
    {
        listing.ColumnWidth -= 2f;
        WindowSize size = Settings.size;
        Mirror(size);
        tabSize.DoSettings(listing, tabName, cards);
        size.fitWidth = tabSize.fitWidth;
        size.widthScale = tabSize.widthScale;
        size.fitHeight = tabSize.fitHeight;
        size.heightScale = tabSize.heightScale;
        if (SettingsCards.ResetButton(listing, resetLabel, !Settings.size.IsDefault, resetTip, resetNothing))
            Settings.ResetWindow();
    }

    private static void EndingsCard(Listing_Standard listing)
    {
        listing.ColumnWidth -= 2f;
        ColonyHistorySettings settings = Settings;
        SettingsCards.Tick(listing, HistoryLooks.LostTex, Theme.TextDim, gameOverLabel, ref settings.gameOverScreen, gameOverTip, true);
        SettingsCards.Tick(listing, HistoryLooks.VictoryTex, Theme.TextDim, victoryLabel, ref settings.victoryScreen, victoryTip, true);
        if (SettingsCards.ResetButton(listing, resetLabel, !settings.gameOverScreen || !settings.victoryScreen, resetTip, resetNothing))
            settings.ResetEndings();
    }

    private static void Mirror(WindowSize size)
    {
        tabSize.fitWidth = size.fitWidth;
        tabSize.widthScale = size.widthScale;
        tabSize.fitHeight = size.fitHeight;
        tabSize.heightScale = size.heightScale;
    }
}
