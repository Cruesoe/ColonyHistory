using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ColonyHistory;

// Fills in what an existing save still holds the first time it loads with the mod
public partial class ColonyHistoryRecord
{
    private const string EmergencePrefix = "BRM_Emergence_";

    private void Backfill()
    {
        int now = Find.TickManager.TicksGame;
        List<HistoryEntry> found = new();
        TryBackfill("letters and messages", () => BackfillArchive(found));
        Dictionary<ResearchProjectDef, int> researchTicks = new();
        List<(TechLevel level, int tick)> eras = new();
        TryBackfill("the research log", () => ReadResearchLog(researchTicks, eras));
        TryBackfill("research", () => BackfillResearch(found, researchTicks));
        TryBackfill("eras", () => BackfillEras(found, eras));
        TryBackfill("colonists", () => BackfillMembers(found, now));
        TryBackfill("milestones", () => BackfillMilestones(found));
        foreach (HistoryEntry entry in found)
            entry.reconstructed = true;
        entries.InsertRange(0, found);
    }

    // Corrects births recorded as arrivals and deaths recorded without a cause, while the save still holds the pawn
    private void Repair()
    {
        Dictionary<string, Pawn>? pawns = null;
        Pawn? PawnOf(HistoryEntry entry)
        {
            if (pawns == null)
            {
                pawns = new Dictionary<string, Pawn>();
                foreach (Pawn pawn in PawnsFinder.All_AliveOrDead.ToList())
                {
                    if (pawn != null)
                        pawns[pawn.ThingID] = pawn;
                }
            }
            return pawns.TryGetValue(entry.pawnIds[0], out Pawn? found) ? found : null;
        }

        foreach (HistoryEntry entry in entries)
        {
            if (entry.pawnIds.Count == 0)
                continue;
            if (entry.category == HistoryCategory.Arrival && entry.kind is ArrivalKind.Arrived or ArrivalKind.Joined)
            {
                Pawn? pawn = PawnOf(entry);
                int born = pawn == null ? HistoryEntry.Undated : HistoryPawns.BirthTickInColony(pawn);
                if (born == HistoryEntry.Undated || (entry.kind == ArrivalKind.Joined && Math.Abs(entry.tick - born) > GenDate.TicksPerDay))
                    continue;
                entry.kind = ArrivalKind.Born;
                entry.tick = born;
            }
            else if (entry.category == HistoryCategory.Death && entry.detail.NullOrEmpty())
            {
                Pawn? pawn = PawnOf(entry);
                if (pawn != null && pawn.Dead)
                    entry.detail = HistoryPawns.CauseOfDeath(pawn);
            }
            else if (entry.category == HistoryCategory.Death)
                entry.detail = HistoryPawns.WithoutStage(entry.detail!);
        }
    }

    private static void TryBackfill(string what, Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            Log.Warning($"[Colony History] Could not fill in {what} from the save.\n{exception}");
        }
    }

    private static void BackfillArchive(List<HistoryEntry> found)
    {
        foreach (IArchivable archivable in Find.Archive.ArchivablesListForReading.ToList())
            found.Add(ArchiveEntries.From(archivable));
    }

    // Semi Random Research keeps the last 40 finished projects with their ticks; its emergence projects mark eras
    private static void ReadResearchLog(Dictionary<ResearchProjectDef, int> ticks, List<(TechLevel, int)> eras)
    {
        Type? trackerType = AccessTools.TypeByName("CM_Semi_Random_Research.ResearchTracker");
        WorldComponent? tracker = trackerType == null ? null : Find.World.components.FirstOrDefault(trackerType.IsInstanceOfType);
        if (tracker == null || AccessTools.Property(trackerType, "CompletedHistory")?.GetValue(tracker) is not IEnumerable history)
            return;
        foreach (object item in history)
        {
            ResearchProjectDef? project = Traverse.Create(item).Field("project").GetValue<ResearchProjectDef>();
            int tick = Traverse.Create(item).Field("tick").GetValue<int>();
            if (project == null)
                continue;
            ticks[project] = tick;
            if (project.defName.StartsWith(EmergencePrefix)
                && Enum.TryParse(project.defName.Substring(EmergencePrefix.Length), out TechLevel level))
                eras.Add((level, tick));
        }
    }

    private static void BackfillResearch(List<HistoryEntry> found, Dictionary<ResearchProjectDef, int> ticks)
    {
        foreach (ResearchProjectDef project in DefDatabase<ResearchProjectDef>.AllDefsListForReading)
        {
            if (!project.IsFinished)
                continue;
            int tick = ticks.TryGetValue(project, out int known) ? known : HistoryEntry.Undated;
            found.Add(new HistoryEntry(HistoryCategory.Research, project.defName, tick) { label = project.LabelCap });
        }
    }

    // Eras from an era tracker component when present, otherwise from the research log, otherwise the current era undated
    private void BackfillEras(List<HistoryEntry> found, List<(TechLevel level, int tick)> fromLog)
    {
        List<(TechLevel level, int tick)> eras = ReadEraTracker();
        if (eras.Count == 0 && fromLog.Count > 0)
        {
            eras = fromLog.OrderBy(e => e.tick).ToList();
            if (eras[0].level > TechLevel.Animal)
                eras.Insert(0, (eras[0].level - 1, 0));
        }
        TechLevel current = Faction.OfPlayer.def.techLevel;
        if (eras.Count == 0)
            eras.Add((current, HistoryEntry.Undated));
        foreach ((TechLevel level, int tick) in eras)
            found.Add(EraEntry(level, tick));
        lastEra = eras.Max(e => e.level);
    }

    // The tracker's "records" field holds a list of entries with level and tick
    private static List<(TechLevel, int)> ReadEraTracker()
    {
        List<(TechLevel, int)> result = new();
        Type? trackerType = AccessTools.TypeByName("MyPatches.EraHistory");
        GameComponent? tracker = trackerType == null ? null : Current.Game.components.FirstOrDefault(trackerType.IsInstanceOfType);
        if (tracker == null || AccessTools.Field(trackerType, "records")?.GetValue(tracker) is not IEnumerable records)
            return result;
        foreach (object record in records)
            result.Add((Traverse.Create(record).Field("level").GetValue<TechLevel>(), Traverse.Create(record).Field("tick").GetValue<int>()));
        return result;
    }

    private void BackfillMembers(List<HistoryEntry> found, int now)
    {
        foreach (Pawn pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction.ToList())
        {
            if (!HistoryPawns.IsColonyMember(pawn))
                continue;
            knownMembers.Add(pawn.ThingID);
            int born = HistoryPawns.BirthTickInColony(pawn);
            HistoryEntry arrival = born != HistoryEntry.Undated
                ? new HistoryEntry(HistoryCategory.Arrival, ArrivalKind.Born, born)
                : new HistoryEntry(HistoryCategory.Arrival, ArrivalKind.Arrived, ArrivalTick(pawn, now));
            found.Add(arrival.WithPawn(pawn));
        }
        foreach (Pawn pawn in PawnsFinder.All_AliveOrDead.ToList())
        {
            if (pawn == null || !pawn.Dead || pawn.Faction != Faction.OfPlayer || !pawn.RaceProps.Humanlike)
                continue;
            found.Add(new HistoryEntry(HistoryCategory.Death, null, DeathTick(pawn)) { detail = HistoryPawns.CauseOfDeath(pawn) }.WithPawn(pawn));
        }
    }

    private static int ArrivalTick(Pawn pawn, int now)
    {
        if (pawn.records == null)
            return HistoryEntry.Undated;
        float time = pawn.records.GetValue(RecordDefOf.TimeAsColonistOrColonyAnimal);
        if (RecordDefOf.TimeAsChildInColony != null)
            time += pawn.records.GetValue(RecordDefOf.TimeAsChildInColony);
        return Math.Max(0, now - (int)time);
    }

    private static int DeathTick(Pawn pawn)
    {
        if (pawn.Corpse != null)
            return Find.TickManager.TicksGame - pawn.Corpse.Age;
        return pawn.becameWorldPawnTickAbs >= 0 ? GenDate.TickAbsToGame(pawn.becameWorldPawnTickAbs) : HistoryEntry.Undated;
    }
}
