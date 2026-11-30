namespace ColonyHistory.Endings;

// Which ending is calling ShowCredits. Session lifetime; cleared when a game is loaded or started.
public static class EndingContext
{
    public static string? Current { get; private set; }

    // The ending quest's ship countdown runs for a few seconds before the credits, after its colonists are gone
    private static string? pendingQuestEnding;
    private static int pendingSentAway;

    public static int SentAway { get; private set; }

    public static void Begin(string kind)
    {
        Current = kind;
    }

    public static void End()
    {
        Current = null;
        SentAway = 0;
    }

    public static void QuestCountdown(string kind, int sentAway)
    {
        pendingQuestEnding = kind;
        pendingSentAway = sentAway;
    }

    public static void ShipCountdownEnded(bool builtShip)
    {
        if (!builtShip && pendingQuestEnding != null)
        {
            Current = pendingQuestEnding;
            SentAway = pendingSentAway;
        }
        else
        {
            Current = EndingKind.Ship;
        }
        pendingQuestEnding = null;
        pendingSentAway = 0;
    }

    public static void Clear()
    {
        End();
        pendingQuestEnding = null;
        pendingSentAway = 0;
    }
}
