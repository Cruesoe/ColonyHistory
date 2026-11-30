using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyHistory.Views;

// Display strings for one entry, built once. Entries never change after they're recorded, so the cache lives for the game.
public class EntryText
{
    private static readonly Dictionary<HistoryEntry, EntryText> cache = new();
    private static Game? cacheGame;

    public string text = "";
    public string date = "";
    public string day = "";
    public string search = "";
    public string tipBody = "";
    public Color? tint;

    public static void Clear()
    {
        cache.Clear();
        cacheGame = null;
    }

    public static EntryText Of(HistoryEntry entry)
    {
        if (cacheGame != Current.Game)
        {
            cache.Clear();
            cacheGame = Current.Game;
        }
        if (!cache.TryGetValue(entry, out EntryText? found))
        {
            found = Build(entry);
            cache[entry] = found;
        }
        return found;
    }

    private static EntryText Build(HistoryEntry entry)
    {
        EntryText built = new()
        {
            text = entry.Describe().StripTags(),
            date = HistoryDates.Full(entry.tick),
            day = entry.Dated ? Find.ActiveLanguageWorker.OrdinalNumber(HistoryDates.Day(entry.tick)) : "",
        };
        StringBuilder tip = new();
        if (!entry.text.NullOrEmpty())
            tip.AppendLine(entry.text!.StripTags().TrimEndNewlines()).AppendLine();
        if (entry.category == HistoryCategory.Raid && entry.value > 0f)
            tip.AppendLine("ColonyHistory_RaidPoints".Translate(Mathf.RoundToInt(entry.value)));
        if (entry.category == HistoryCategory.Raid && !entry.detail.NullOrEmpty())
            tip.AppendLine("ColonyHistory_RaidTarget".Translate(entry.detail));
        if (entry.pawnNames.Count > 0)
            tip.AppendLine("ColonyHistory_Involved".Translate(entry.pawnNames.ToCommaList()));
        tip.Append(built.date);
        if (entry.reconstructed)
            tip.AppendLine().AppendLine().Append("ColonyHistory_ReconstructedTip".Translate());
        built.tipBody = tip.ToString();
        built.search = (built.text + " " + string.Join(" ", entry.pawnNames) + " " + (entry.text ?? "")).ToLowerInvariant();
        if (entry.category == HistoryCategory.Letter && entry.kind != null)
        {
            LetterDef? def = DefDatabase<LetterDef>.GetNamedSilentFail(entry.kind);
            if (def != null)
                built.tint = def.color;
        }
        return built;
    }
}
