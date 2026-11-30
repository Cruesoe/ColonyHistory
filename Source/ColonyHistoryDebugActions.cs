using System.Linq;
using System.Text;
using ColonyHistory.Endings;
using LudeonTK;
using Verse;

namespace ColonyHistory;

public static class ColonyHistoryDebugActions
{
    [DebugAction("Colony History", "Show record", allowedGameStates = AllowedGameStates.Playing)]
    private static void ShowRecord()
    {
        ColonyHistoryRecord? record = ColonyHistoryRecord.Instance;
        if (record == null)
            return;
        StringBuilder text = new();
        foreach (HistoryEntry entry in record.EntriesForReading.OrderBy(e => e.tick))
            text.Append(HistoryDates.Full(entry.tick)).Append("  [").Append(entry.category).Append(entry.reconstructed ? ", reconstructed" : "").Append("]  ").AppendLine(entry.Describe());
        Log.Message("[Colony History] " + record.EntriesForReading.Count + " entries\n" + text);
        Find.WindowStack.Add(new Dialog_MessageBox(text.ToString().TrimEndNewlines()));
    }

    [DebugAction("Colony History", "Preview game-over screen", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void PreviewGameOver() => EndingController.Preview(victory: false);

    [DebugAction("Colony History", "Preview victory screen", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void PreviewVictory() => EndingController.Preview(victory: true);
}
