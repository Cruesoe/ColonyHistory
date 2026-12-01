using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ColonyHistory;

public static class HistoryPawns
{
    public static bool IsColonyMember(Pawn? pawn)
    {
        Faction? player = Faction.OfPlayerSilentFail;
        return pawn != null && player != null && pawn.Faction == player
            && pawn.RaceProps.Humanlike && !pawn.IsQuestLodger();
    }

    public static string NameOf(Pawn pawn)
    {
        return pawn.Name != null ? pawn.Name.ToStringFull : pawn.LabelCap.ToString();
    }

    public static bool Recording => Current.ProgramState == ProgramState.Playing && ColonyHistoryRecord.Instance != null;

    public static bool IsNewborn(Pawn pawn, int withinTicks) => pawn.ageTracker != null && pawn.ageTracker.AgeBiologicalTicks <= withinTicks;

    // The game tick of birth when the pawn was born during this game to a colony parent, or spent its whole life in the colony; otherwise Undated
    public static int BirthTickInColony(Pawn pawn)
    {
        if (pawn.ageTracker == null)
            return HistoryEntry.Undated;
        int now = Find.TickManager.TicksGame;
        long age = pawn.ageTracker.AgeChronologicalTicks;
        if (age > now)
            return HistoryEntry.Undated;
        int birth = now - (int)age;
        if (ColonyParent(pawn.GetMother()) || ColonyParent(pawn.GetFather()))
            return birth;
        if (pawn.records == null)
            return HistoryEntry.Undated;
        float time = pawn.records.GetValue(RecordDefOf.TimeAsColonistOrColonyAnimal);
        if (RecordDefOf.TimeAsChildInColony != null)
            time += pawn.records.GetValue(RecordDefOf.TimeAsChildInColony);
        return time >= age - GenDate.TicksPerDay ? birth : HistoryEntry.Undated;
    }

    private static bool ColonyParent(Pawn? parent) => parent != null && parent.Faction == Faction.OfPlayerSilentFail && parent.RaceProps.Humanlike;

    // The hediff that killed a dead pawn, by its source when it has one
    public static string? CauseOfDeath(Pawn pawn)
    {
        List<Hediff>? hediffs = pawn.health?.hediffSet?.hediffs;
        if (hediffs == null)
            return null;
        Hediff? lethal = null;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff hediff = hediffs[i];
            bool killing;
            try
            {
                killing = hediff.CauseDeathNow();
            }
            catch (Exception)
            {
                killing = hediff.def.lethalSeverity > 0f && hediff.Severity >= hediff.def.lethalSeverity;
            }
            if (killing)
                lethal = hediff;
        }
        if (lethal == null)
            return null;
        return lethal.sourceLabel.NullOrEmpty() ? lethal.LabelBaseCap : lethal.sourceLabel.CapitalizeFirst();
    }

    // Session lifetime: every hediff stage label, built on first use
    private static HashSet<string>? stageLabels;

    // "Flu (extreme)" becomes "Flu"; causes saved before severity was left out
    public static string WithoutStage(string cause)
    {
        if (!cause.EndsWith(")"))
            return cause;
        int open = cause.LastIndexOf(" (", StringComparison.Ordinal);
        if (open <= 0)
            return cause;
        if (stageLabels == null)
        {
            stageLabels = new HashSet<string>();
            foreach (HediffDef def in DefDatabase<HediffDef>.AllDefsListForReading)
            {
                if (def.stages == null)
                    continue;
                foreach (HediffStage stage in def.stages)
                {
                    if (!stage.label.NullOrEmpty())
                        stageLabels.Add(stage.label);
                }
            }
        }
        return stageLabels.Contains(cause.Substring(open + 2, cause.Length - open - 3)) ? cause.Substring(0, open) : cause;
    }
}
