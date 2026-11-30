using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonyHistory;

// Dates at the colony's longitude. The place is read once per game, from the first home map or player settlement.
public static class HistoryDates
{
    private static Game? placeGame;
    private static Vector2 place;

    public static void Clear() => placeGame = null;

    public static Vector2 Place
    {
        get
        {
            if (placeGame != Current.Game)
            {
                placeGame = Current.Game;
                place = FindPlace();
            }
            return place;
        }
    }

    private static Vector2 FindPlace()
    {
        Map? map = Find.AnyPlayerHomeMap ?? Find.CurrentMap;
        if (map != null && map.Tile.Valid)
            return Find.WorldGrid.LongLatOf(map.Tile);
        List<Settlement> settlements = Find.WorldObjects.Settlements;
        for (int i = 0; i < settlements.Count; i++)
        {
            if (settlements[i].Faction == Faction.OfPlayerSilentFail && settlements[i].Tile.Valid)
                return Find.WorldGrid.LongLatOf(settlements[i].Tile);
        }
        return Vector2.zero;
    }

    public static string Full(int tick) => tick == HistoryEntry.Undated
        ? "ColonyHistory_Undated".Translate().ToString()
        : GenDate.DateFullStringAt(GenDate.TickGameToAbs(tick), Place);

    public static string Short(int tick) => tick == HistoryEntry.Undated
        ? "ColonyHistory_Undated".Translate().ToString()
        : GenDate.DateShortStringAt(GenDate.TickGameToAbs(tick), Place);

    public static int Year(int tick) => GenDate.Year(GenDate.TickGameToAbs(tick), Place.x);

    public static Quadrum Quadrum(int tick) => GenDate.Quadrum(GenDate.TickGameToAbs(tick), Place.x);

    public static int Day(int tick) => GenDate.DayOfQuadrum(GenDate.TickGameToAbs(tick), Place.x) + 1;

    public static string Period(int ticks) => Mathf.Max(ticks, 0).ToStringTicksToPeriod(allowSeconds: false);
}
