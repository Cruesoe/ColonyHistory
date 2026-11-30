using System.Linq;
using System.Text;
using LudeonTK;
using RimWorld;
using UnityEngine;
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
        Vector2 location = Find.WorldGrid.LongLatOf(Find.CurrentMap?.Tile ?? Find.AnyPlayerHomeMap?.Tile ?? 0);
        StringBuilder text = new();
        foreach (HistoryEntry entry in record.EntriesForReading.OrderBy(e => e.tick))
        {
            string date = entry.Dated ? GenDate.DateFullStringAt(GenDate.TickGameToAbs(entry.tick), location) : "ColonyHistory_Undated".Translate().ToString();
            text.Append(date).Append("  [").Append(entry.category).Append(entry.reconstructed ? ", reconstructed" : "").Append("]  ").AppendLine(entry.Describe());
        }
        Log.Message("[Colony History] " + record.EntriesForReading.Count + " entries\n" + text);
        Find.WindowStack.Add(new Dialog_MessageBox(text.ToString().TrimEndNewlines()));
    }
}
