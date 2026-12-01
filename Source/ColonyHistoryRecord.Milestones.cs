using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ColonyHistory;

public partial class ColonyHistoryRecord
{
    public static readonly float[] WealthThresholds = { 10000f, 25000f, 50000f, 100000f, 250000f, 500000f, 1000000f };
    public static readonly int[] PopulationThresholds = { 5, 10, 15, 20, 30, 50, 75, 100 };

    private int wealthReached;
    private int populationReached;
    private float peakWealth;
    private int peakPopulation;
    // False on saves recorded before milestones existed, which get them filled in once
    private bool milestonesSeeded;

    public float PeakWealth => peakWealth;

    public int PeakPopulation => peakPopulation;

    public static float ColonyWealth()
    {
        float wealth = 0f;
        List<Map> maps = Find.Maps;
        for (int i = 0; i < maps.Count; i++)
        {
            if (maps[i].IsPlayerHome)
                wealth += maps[i].wealthWatcher.WealthTotal;
        }
        return wealth;
    }

    public static int Population()
    {
        List<Pawn> free = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists_NoLodgers;
        int count = 0;
        for (int i = 0; i < free.Count; i++)
        {
            if (!free[i].IsSlave)
                count++;
        }
        return count;
    }

    private void CheckMilestones()
    {
        int now = Find.TickManager.TicksGame;
        float wealth = ColonyWealth();
        int population = Population();
        peakWealth = Math.Max(peakWealth, wealth);
        peakPopulation = Math.Max(peakPopulation, population);
        while (wealthReached < WealthThresholds.Length && wealth >= WealthThresholds[wealthReached])
            entries.Add(Milestone(MilestoneKind.Wealth, WealthThresholds[wealthReached++], now));
        while (populationReached < PopulationThresholds.Length && population >= PopulationThresholds[populationReached])
            entries.Add(Milestone(MilestoneKind.Population, PopulationThresholds[populationReached++], now));
    }

    private void SeedMilestones()
    {
        if (milestonesSeeded)
            return;
        List<HistoryEntry> found = new();
        TryBackfill("milestones", () => BackfillMilestones(found));
        foreach (HistoryEntry entry in found)
            entry.reconstructed = true;
        entries.AddRange(found);
    }

    private static HistoryEntry Milestone(string kind, float value, int tick) => new(HistoryCategory.Milestone, kind, tick) { value = value };

    // Wealth thresholds are dated from vanilla's wealth graph, which samples every recordTicksFrequency ticks from the start
    private void BackfillMilestones(List<HistoryEntry> found)
    {
        milestonesSeeded = true;
        HistoryAutoRecorderDef? def = DefDatabase<HistoryAutoRecorderDef>.GetNamedSilentFail("Wealth_Total");
        List<float>? samples = null;
        if (def != null)
        {
            foreach (HistoryAutoRecorderGroup group in Find.History.Groups())
            {
                foreach (HistoryAutoRecorder recorder in group.recorders)
                {
                    if (recorder.def == def)
                        samples = recorder.records;
                }
            }
        }
        if (samples != null)
        {
            for (int i = 0; i < samples.Count; i++)
            {
                peakWealth = Math.Max(peakWealth, samples[i]);
                while (wealthReached < WealthThresholds.Length && samples[i] >= WealthThresholds[wealthReached])
                    found.Add(Milestone(MilestoneKind.Wealth, WealthThresholds[wealthReached++], i * def!.recordTicksFrequency));
            }
        }
        peakPopulation = Population();
        while (populationReached < PopulationThresholds.Length && peakPopulation >= PopulationThresholds[populationReached])
            found.Add(Milestone(MilestoneKind.Population, PopulationThresholds[populationReached++], HistoryEntry.Undated));
    }

    private void ExposeMilestones()
    {
        Scribe_Values.Look(ref wealthReached, "wealthReached");
        Scribe_Values.Look(ref populationReached, "populationReached");
        Scribe_Values.Look(ref peakWealth, "peakWealth");
        Scribe_Values.Look(ref peakPopulation, "peakPopulation");
        Scribe_Values.Look(ref milestonesSeeded, "milestonesSeeded");
    }
}
