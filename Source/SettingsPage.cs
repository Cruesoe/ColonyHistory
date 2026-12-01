using UnityEngine;
using Verse;

namespace ColonyHistory;

// The vanilla settings page; the UI Rethemed add-on draws its own
[StaticConstructorOnStartup]
public static class SettingsPage
{
    private const float Gap = 24f;
    private static readonly Listing_Standard left = new();
    private static readonly Listing_Standard right = new();

    // Session lifetime, from translations only
    private static readonly string windowTitle = "ColonyHistory_Settings_Window".Translate();
    private static readonly string endingsTitle = "ColonyHistory_Settings_Endings".Translate();
    private static readonly string fitWidth = "ColonyHistory_Settings_FitWidth".Translate();
    private static readonly string fitWidthTip = "ColonyHistory_Settings_FitWidthTip".Translate();
    private static readonly string fitHeight = "ColonyHistory_Settings_FitHeight".Translate();
    private static readonly string fitHeightTip = "ColonyHistory_Settings_FitHeightTip".Translate();
    private static readonly string widthTip = "ColonyHistory_Settings_WidthTip".Translate();
    private static readonly string heightTip = "ColonyHistory_Settings_HeightTip".Translate();
    private static readonly string gameOverLabel = "ColonyHistory_Settings_GameOver".Translate();
    private static readonly string gameOverTip = "ColonyHistory_Settings_GameOverTip".Translate();
    private static readonly string victoryLabel = "ColonyHistory_Settings_Victory".Translate();
    private static readonly string victoryTip = "ColonyHistory_Settings_VictoryTip".Translate();
    private static readonly string resetLabel = "ColonyHistory_Settings_Reset".Translate();

    // Rebuilt only when the value it shows changes
    private static string widthLabel = "";
    private static float widthShown = -1f;
    private static string heightLabel = "";
    private static float heightShown = -1f;

    public static void Draw(Rect rect)
    {
        ColonyHistorySettings settings = ColonyHistoryMod.Settings;
        WindowSize size = settings.size;
        Relabel(size);
        float half = Mathf.Floor((rect.width - Gap) / 2f);

        left.Begin(new Rect(rect.x, rect.y, half, rect.height));
        Heading(left, windowTitle);
        left.CheckboxLabeled(fitWidth, ref size.fitWidth, fitWidthTip);
        if (!size.fitWidth)
            size.widthScale = Mathf.Round(left.SliderLabeled(widthLabel, size.widthScale, size.widthRange.min, size.widthRange.max, 0.6f, widthTip) * 100f) / 100f;
        left.CheckboxLabeled(fitHeight, ref size.fitHeight, fitHeightTip);
        if (!size.fitHeight)
            size.heightScale = Mathf.Round(left.SliderLabeled(heightLabel, size.heightScale, size.heightRange.min, size.heightRange.max, 0.6f, heightTip) * 100f) / 100f;
        if (!size.IsDefault && left.ButtonText(resetLabel, null, 0.3f))
            settings.ResetWindow();
        left.End();

        right.Begin(new Rect(rect.xMax - half, rect.y, half, rect.height));
        Heading(right, endingsTitle);
        right.CheckboxLabeled(gameOverLabel, ref settings.gameOverScreen, gameOverTip);
        right.CheckboxLabeled(victoryLabel, ref settings.victoryScreen, victoryTip);
        if ((!settings.gameOverScreen || !settings.victoryScreen) && right.ButtonText(resetLabel, null, 0.3f))
            settings.ResetEndings();
        right.End();
    }

    private static void Heading(Listing_Standard listing, string title)
    {
        Text.Font = GameFont.Medium;
        listing.Label(title);
        Text.Font = GameFont.Small;
        listing.GapLine();
    }

    private static void Relabel(WindowSize size)
    {
        if (size.widthScale != widthShown)
        {
            widthShown = size.widthScale;
            widthLabel = "ColonyHistory_Settings_Width".Translate(widthShown.ToStringPercent());
        }
        if (size.heightScale != heightShown)
        {
            heightShown = size.heightScale;
            heightLabel = "ColonyHistory_Settings_Height".Translate(heightShown.ToStringPercent());
        }
    }
}
