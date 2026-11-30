using UIRethemed.Core;
using Verse;

namespace ColonyHistory;

public class ColonyHistorySettings : ModSettings
{
    public readonly TabSize size = new(new FloatRange(0.7f, 1.3f), new FloatRange(0.8f, 1.2f), true, true);
    public bool gameOverScreen = true;
    public bool victoryScreen = true;

    public override void ExposeData()
    {
        base.ExposeData();
        size.Look();
        Scribe_Values.Look(ref gameOverScreen, "gameOverScreen", true);
        Scribe_Values.Look(ref victoryScreen, "victoryScreen", true);
    }

    public void ResetWindow() => size.Reset();

    public void ResetEndings()
    {
        gameOverScreen = true;
        victoryScreen = true;
    }
}
