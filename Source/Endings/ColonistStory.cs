using System;
using System.Collections.Generic;
using ColonyHistory.Views;
using RimWorld;
using Verse;

namespace ColonyHistory.Endings;

public class ColonistStory
{
    private const int MostRelations = 8;
    private const int MostDeeds = 8;

    public readonly EndingColonist colonist;
    public string fullName = "";
    public readonly List<string> facts = new();
    public string childhood = "";
    public string adulthood = "";
    public string traits = "";
    public readonly List<StorySkill> skills = new();
    public readonly List<StoryLine> relations = new();
    public readonly List<StoryLine> deeds = new();
    public readonly List<TimelineRow> rows = new();

    private ColonistStory(EndingColonist colonist)
    {
        this.colonist = colonist;
    }

    public static ColonistStory Build(EndingColonist colonist, List<EndingColonist> roster, List<EraSpan> eras)
    {
        Pawn pawn = colonist.pawn;
        ColonistStory story = new(colonist) { fullName = pawn.Name?.ToStringFull ?? colonist.name };
        story.Try(() => story.Facts(pawn));
        story.Try(() => story.Backstory(pawn));
        story.Try(() => story.Traits(pawn));
        story.Try(() => story.Skills(pawn));
        story.Try(() => story.Relations(pawn, roster));
        story.Try(() => story.Deeds(pawn));
        ColonyHistoryRecord? record = ColonyHistoryRecord.Instance;
        if (record != null)
        {
            TimelineFilter mine = new() { pawnId = pawn.ThingID, newestFirst = false };
            Timeline.Build(record.EntriesForReading, mine, eras, story.rows, new int[HistoryLooks.Categories.Length]);
        }
        return story;
    }

    // Pawn data can be partly missing after a wipe; each part is read on its own
    private void Try(Action read)
    {
        try
        {
            read();
        }
        catch (Exception)
        {
        }
    }

    private void Facts(Pawn pawn)
    {
        if (!colonist.HonorLabel.NullOrEmpty())
            facts.Add(colonist.HonorLabel);
        Pawn_AgeTracker age = pawn.ageTracker;
        string gender = pawn.gender != Gender.None ? pawn.gender.GetLabel(pawn.AnimalOrWildMan()).CapitalizeFirst() : "";
        string ageLine = gender.NullOrEmpty() ? "ColonyHistory_AgeOnly".Translate(age.AgeBiologicalYears) : "ColonyHistory_Age".Translate(age.AgeBiologicalYears, gender);
        if (age.AgeChronologicalYears > age.AgeBiologicalYears + 1)
            ageLine += " " + "ColonyHistory_Chronological".Translate(age.AgeChronologicalYears);
        facts.Add(ageLine);
        if (colonist.timeInColony >= GenDate.TicksPerDay)
            facts.Add("ColonyHistory_TimeInColony".Translate(HistoryDates.Period((int)colonist.timeInColony)));
        if (colonist.dead && !colonist.deathDate.NullOrEmpty())
            facts.Add(colonist.deathCause.NullOrEmpty() ? "ColonyHistory_Died".Translate(colonist.deathDate) : "ColonyHistory_DiedOf".Translate(colonist.deathDate, colonist.deathCause));
        else
            facts.Add(colonist.status);
    }

    private void Backstory(Pawn pawn)
    {
        if (pawn.story?.Childhood != null)
            childhood = pawn.story.Childhood.TitleCapFor(pawn.gender);
        if (pawn.story?.Adulthood != null)
            adulthood = pawn.story.Adulthood.TitleCapFor(pawn.gender);
    }

    private void Traits(Pawn pawn)
    {
        List<Trait>? list = pawn.story?.traits?.TraitsSorted;
        if (list == null)
            return;
        List<string> labels = new();
        for (int i = 0; i < list.Count; i++)
        {
            if (!list[i].Suppressed)
                labels.Add(list[i].LabelCap);
        }
        traits = string.Join(", ", labels);
    }

    private void Skills(Pawn pawn)
    {
        List<SkillRecord>? records = pawn.skills?.skills;
        if (records == null)
            return;
        List<SkillRecord> ordered = new(records);
        // Vanilla lists skills by descending listOrder
        ordered.Sort((a, b) => b.def.listOrder.CompareTo(a.def.listOrder));
        for (int i = 0; i < ordered.Count; i++)
        {
            SkillRecord record = ordered[i];
            skills.Add(new StorySkill
            {
                label = record.def.skillLabel.NullOrEmpty() ? record.def.LabelCap.ToString() : record.def.skillLabel.CapitalizeFirst(),
                level = record.Level,
                passion = record.passion,
                disabled = record.TotallyDisabled,
            });
        }
    }

    // Children, siblings and other family are implied relations, found by asking about each candidate pawn
    private void Relations(Pawn pawn, List<EndingColonist> roster)
    {
        Pawn_RelationsTracker? tracker = pawn.relations;
        if (tracker == null)
            return;
        List<Pawn> candidates = new();
        HashSet<Pawn> seen = new() { pawn };
        for (int i = 0; i < roster.Count; i++)
        {
            if (seen.Add(roster[i].pawn))
                candidates.Add(roster[i].pawn);
        }
        Try(() =>
        {
            foreach (Pawn related in tracker.PotentiallyRelatedPawns)
            {
                if (related != null && seen.Add(related))
                    candidates.Add(related);
            }
        });
        List<(PawnRelationDef def, Pawn other)> found = new();
        for (int i = 0; i < candidates.Count; i++)
        {
            Pawn other = candidates[i];
            EndingColonist? entry = roster.Find(c => c.pawn == other);
            if (entry == null && !other.EverSeenByPlayer)
                continue;
            PawnRelationDef? def = null;
            Try(() => def = PawnRelationUtility.GetMostImportantRelation(pawn, other));
            if (def != null)
                found.Add((def, other));
        }
        found.Sort((a, b) => b.def.importance != a.def.importance ? b.def.importance.CompareTo(a.def.importance) : string.CompareOrdinal(a.other.LabelShort, b.other.LabelShort));
        for (int i = 0; i < found.Count && i < MostRelations; i++)
        {
            (PawnRelationDef def, Pawn other) = found[i];
            string label = other.gender == Gender.Female && !def.labelFemale.NullOrEmpty() ? def.labelFemale : def.label;
            relations.Add(new StoryLine
            {
                label = label.CapitalizeFirst(),
                value = other.Name?.ToStringShort ?? other.LabelShortCap,
                colonist = roster.Find(c => c.pawn == other),
            });
        }
    }

    private void Deeds(Pawn pawn)
    {
        Pawn_RecordsTracker? records = pawn.records;
        if (records == null)
            return;
        RecordDef?[] notable =
        {
            RecordDefOf.Kills, RecordDefOf.PawnsDowned, RecordDefOf.TimesInMentalState, RecordDefOf.OperationsPerformed,
            RecordDefOf.TimesTendedOther, RecordDefOf.PrisonersRecruited, RecordDefOf.AnimalsTamed, RecordDefOf.MealsCooked,
            RecordDefOf.ThingsCrafted, RecordDefOf.ThingsConstructed, RecordDefOf.ResearchPointsResearched, RecordDefOf.CellsMined,
            RecordDefOf.PlantsHarvested, RecordDefOf.CorpsesBuried,
        };
        for (int i = 0; i < notable.Length && deeds.Count < MostDeeds; i++)
        {
            RecordDef? def = notable[i];
            if (def == null)
                continue;
            float value = records.GetValue(def);
            if (value >= 1f)
                deeds.Add(new StoryLine { label = def.LabelCap, value = Math.Round(value).ToString("N0") });
        }
    }
}
