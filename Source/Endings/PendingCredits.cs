using Verse;

namespace ColonyHistory.Endings;

// The arguments vanilla passed to ShowCredits, played when the player asks for the credits
public class PendingCredits
{
    public readonly string victoryText;
    public readonly SongDef? song;
    public readonly bool exitToMainMenu;
    public readonly float songStartDelay;

    public PendingCredits(string victoryText, SongDef? song, bool exitToMainMenu, float songStartDelay)
    {
        this.victoryText = victoryText;
        this.song = song;
        this.exitToMainMenu = exitToMainMenu;
        this.songStartDelay = songStartDelay;
    }
}
