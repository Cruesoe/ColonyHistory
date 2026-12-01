namespace ColonyHistory.Endings;

// Which ending is calling ShowCredits. Session lifetime; cleared when a game is loaded or started.
public static class EndingContext
{
    public static string? Current { get; private set; }

    // The ending quest's ship countdown runs for a few seconds before the credits, after its colonists are gone
    private static string? pendingQuestEnding;

    public static void Begin(string kind)
    {
        Current = kind;
    }

    public static void End()
    {
        Current = null;
    }

    public static void QuestCountdown(string kind)
    {
        pendingQuestEnding = kind;
    }

    public static void ShipCountdownEnded(bool builtShip)
    {
        Current = !builtShip && pendingQuestEnding != null ? pendingQuestEnding : EndingKind.Ship;
        pendingQuestEnding = null;
    }

    public static void Clear()
    {
        End();
        pendingQuestEnding = null;
    }
}
