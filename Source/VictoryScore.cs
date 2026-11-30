using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyHistory;

public class VictoryScore : IExposable
{
    public const int BasePoints = 1000;
    public const int SpeedPoints = 4000;
    public const float SpeedHalfYears = 3f;
    public const int PointsPerSurvivor = 200;
    public const int PointsPerDeath = 150;
    public const float CommitmentFactor = 1.2f;

    public string ending = EndingKind.Victory;
    public int tick;
    public int survivors;
    public int deaths;
    public string difficulty = "";
    public float threatScale = 1f;
    public string storyteller = "";
    public float storytellerFactor = 1f;
    public bool permadeath;

    // Worked out once at the victory and saved, so later weight changes never alter a finished run's score
    public int speedPoints;
    public int survivorPoints;
    public int deathPoints;
    public float difficultyFactor = 1f;
    public float commitmentFactor = 1f;
    public int total;

    public float Years => tick / (float)GenDate.TicksPerYear;

    public int Subtotal => Math.Max(0, BasePoints + speedPoints + survivorPoints - deathPoints);

    private void Work()
    {
        // Full speed points for an instant win, half after SpeedHalfYears, falling towards zero
        speedPoints = Mathf.RoundToInt(SpeedPoints * SpeedHalfYears / (SpeedHalfYears + Years));
        survivorPoints = survivors * PointsPerSurvivor;
        deathPoints = deaths * PointsPerDeath;
        // Rough (threat scale 1) is 1, Peaceful 0.55, Extreme 1.6
        difficultyFactor = 0.5f + Mathf.Clamp(threatScale, 0f, 5f) * 0.5f;
        commitmentFactor = permadeath ? CommitmentFactor : 1f;
        total = Mathf.RoundToInt(Subtotal * difficultyFactor * storytellerFactor * commitmentFactor);
    }

    public static VictoryScore Compute(string ending, int sentAway, ColonyHistoryRecord record)
    {
        Storyteller teller = Find.Storyteller;
        VictoryScore score = new()
        {
            ending = ending,
            tick = Find.TickManager.TicksGame,
            survivors = ColonyHistoryRecord.Population() + sentAway,
            deaths = Math.Max(CountDeaths(record.EntriesForReading), Find.StoryWatcher.statsRecord.colonistsKilled),
            difficulty = teller.difficultyDef?.LabelCap.ToString() ?? "",
            threatScale = teller.difficulty.threatScale,
            storyteller = teller.def?.LabelCap.ToString() ?? "",
            storytellerFactor = StorytellerFactor(teller.def),
            permadeath = Find.GameInfo.permadeathMode,
        };
        score.Work();
        return score;
    }

    private static int CountDeaths(List<HistoryEntry> entries)
    {
        int count = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].category == HistoryCategory.Death)
                count++;
        }
        return count;
    }

    private static float StorytellerFactor(StorytellerDef? def) => def?.defName switch
    {
        "Phoebe" => 0.9f,
        "Randy" => 1.1f,
        _ => 1f,
    };

    public void ExposeData()
    {
        Scribe_Values.Look(ref ending, "ending", EndingKind.Victory);
        Scribe_Values.Look(ref tick, "tick");
        Scribe_Values.Look(ref survivors, "survivors");
        Scribe_Values.Look(ref deaths, "deaths");
        Scribe_Values.Look(ref difficulty, "difficulty", "");
        Scribe_Values.Look(ref threatScale, "threatScale", 1f);
        Scribe_Values.Look(ref storyteller, "storyteller", "");
        Scribe_Values.Look(ref storytellerFactor, "storytellerFactor", 1f);
        Scribe_Values.Look(ref permadeath, "permadeath");
        Scribe_Values.Look(ref speedPoints, "speedPoints");
        Scribe_Values.Look(ref survivorPoints, "survivorPoints");
        Scribe_Values.Look(ref deathPoints, "deathPoints");
        Scribe_Values.Look(ref difficultyFactor, "difficultyFactor", 1f);
        Scribe_Values.Look(ref commitmentFactor, "commitmentFactor", 1f);
        Scribe_Values.Look(ref total, "total");
    }
}
