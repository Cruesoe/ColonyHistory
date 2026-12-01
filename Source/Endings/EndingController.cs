using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyHistory.Endings;

public static class EndingController
{
    // Long enough to see the last death before the screen fades in
    private const float GameOverDelaySeconds = 6f;

    private static ChoiceLetter? pendingLetter;
    private static float showAt = -1f;
    // Checked every frame while the game-over letter is on the stack, so translated once per language
    private static LoadedLanguage? wanderersLanguage;
    private static string wanderersTitle = "";

    public static bool PlayingCredits { get; private set; }

    public static bool IsGameOverLetter(Letter? letter) => letter != null && letter.def == LetterDefOf.GameEnded && !IsWanderersFollowup(letter);

    public static bool ShouldIntercept(Letter? letter) => ColonyHistoryMod.Settings.gameOverScreen && !Dialog_Ending.Broken && IsGameOverLetter(letter);

    // GameEnder replaces the game-over letter with a create-new-wanderers letter of the same def, which stays vanilla
    private static bool IsWanderersFollowup(Letter letter)
    {
        if (wanderersLanguage != LanguageDatabase.activeLanguage)
        {
            wanderersLanguage = LanguageDatabase.activeLanguage;
            wanderersTitle = "GameOverCreateNewWanderers".Translate().RawText;
        }
        string expected = wanderersTitle;
        if (expected.NullOrEmpty() || letter is not ChoiceLetter choice)
            return false;
        return choice.title == expected || choice.Label.RawText == expected;
    }

    public static void ColonyLost(ChoiceLetter? letter)
    {
        HistoryEntry entry = new(HistoryCategory.Ending, EndingKind.ColonyLost, Find.TickManager.TicksGame);
        ColonyHistoryRecord.Record(entry);
        if (ShouldIntercept(letter))
            ShowGameOver(letter, delay: true);
    }

    public static void ShowGameOver(ChoiceLetter? letter, bool delay)
    {
        Dialog_Ending? open = Find.WindowStack.WindowOfType<Dialog_Ending>();
        if (open != null)
        {
            open.UpdateLetter(letter);
            return;
        }
        if (!delay)
        {
            Open(EndingSnapshot.GameOver(letter, preview: false), letter, null);
            return;
        }
        pendingLetter = letter;
        if (showAt < 0f)
            showAt = Time.realtimeSinceStartup + GameOverDelaySeconds;
    }

    // Records the victory; returns true when the ending screen replaces the credits
    public static bool Victory(PendingCredits credits)
    {
        string kind = EndingContext.Current ?? EndingKind.Victory;
        ColonyHistoryRecord.Record(new HistoryEntry(HistoryCategory.Ending, kind, Find.TickManager.TicksGame));
        if (!ColonyHistoryMod.Settings.victoryScreen || Dialog_Ending.Broken || Find.WindowStack.IsOpen<Dialog_Ending>())
            return false;
        ScreenFader.StartFade(Color.clear, 3f);
        Open(EndingSnapshot.Won(kind, credits, preview: false), null, credits);
        return true;
    }

    public static void PlayCredits(PendingCredits credits)
    {
        PlayingCredits = true;
        try
        {
            GameVictoryUtility.ShowCredits(credits.victoryText, credits.song, credits.exitToMainMenu, credits.songStartDelay);
        }
        finally
        {
            PlayingCredits = false;
        }
    }

    public static void TickRealtime()
    {
        if (Current.ProgramState != ProgramState.Playing)
        {
            pendingLetter = null;
            showAt = -1f;
            return;
        }
        if (showAt < 0f || Time.realtimeSinceStartup < showAt)
            return;
        ChoiceLetter? letter = pendingLetter;
        pendingLetter = null;
        showAt = -1f;
        ShowGameOver(letter, delay: false);
    }

    public static void Preview(bool victory)
    {
        EndingSnapshot snapshot = victory
            ? EndingSnapshot.Won(PreviewVictory(), null, preview: true)
            : EndingSnapshot.GameOver(null, preview: true);
        Open(snapshot, null, null);
    }

    // A random ending from those the active DLCs allow
    private static string PreviewVictory()
    {
        List<string> kinds = new() { EndingKind.Ship };
        if (ModsConfig.RoyaltyActive)
            kinds.Add(EndingKind.RoyalAscent);
        if (ModsConfig.IdeologyActive)
            kinds.Add(EndingKind.Archonexus);
        if (ModsConfig.AnomalyActive)
        {
            kinds.Add(EndingKind.VoidEmbraced);
            kinds.Add(EndingKind.VoidDisrupted);
        }
        if (ModsConfig.OdysseyActive)
        {
            kinds.Add(EndingKind.CerebrexScavenged);
            kinds.Add(EndingKind.CerebrexDestroyed);
        }
        return kinds.RandomElement();
    }

    private static void Open(EndingSnapshot snapshot, ChoiceLetter? letter, PendingCredits? credits)
    {
        Find.WindowStack.Add(new Dialog_Ending(snapshot, letter, credits));
    }

    public static void Clear()
    {
        pendingLetter = null;
        showAt = -1f;
        EndingAudio.Volume = 1f;
        EndingContext.Clear();
    }
}
