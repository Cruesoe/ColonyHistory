using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ColonyHistory.Endings;

// Everyone who lived in the colony, gathered at the end. Each source is read on its own, since odd end states can break any one of them.
public static class EndingRoster
{
    public static List<EndingColonist> Gather(bool victory, bool preview)
    {
        List<EndingColonist> roster = new();
        HashSet<Pawn> seen = new();

        void TryAdd(Pawn? pawn)
        {
            if (pawn == null || !seen.Add(pawn) || !IsColonyHuman(pawn))
                return;
            EndingColonist colonist = new()
            {
                pawn = pawn,
                name = pawn.Name?.ToStringShort ?? pawn.LabelCap,
                dead = pawn.Dead,
                kidnapped = IsKidnapped(pawn),
                timeInColony = TimeInColony(pawn),
            };
            if (colonist.dead)
            {
                colonist.deathDate = DeathDate(pawn);
                colonist.deathCause = CauseOfDeath(pawn) ?? "";
            }
            colonist.status = StatusFor(colonist, victory, preview);
            FillRole(colonist, pawn);
            FillRoyalTitle(colonist, pawn);
            roster.Add(colonist);
        }

        Read("living colonists", () =>
        {
            foreach (Pawn pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists.ToListSafe())
                TryAdd(pawn);
        });
        Read("kidnapped colonists", () =>
        {
            List<Pawn>? kidnapped = Faction.OfPlayerSilentFail?.kidnapped?.KidnappedPawnsListForReading;
            if (kidnapped != null)
            {
                foreach (Pawn pawn in kidnapped.ToListSafe())
                    TryAdd(pawn);
            }
        });
        Read("corpses", () =>
        {
            foreach (Map map in Find.Maps.ToListSafe())
            {
                foreach (Thing thing in map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse).ToListSafe())
                {
                    if (thing is Corpse corpse)
                        TryAdd(corpse.InnerPawn);
                }
            }
        });
        Read("world pawns", () =>
        {
            WorldPawns worldPawns = Find.WorldPawns;
            foreach (Pawn pawn in worldPawns.AllPawnsAliveOrDead.ToListSafe())
            {
                if (IncludeWorldPawn(worldPawns, pawn))
                    TryAdd(pawn);
            }
        });
        Read("dead pawns", () =>
        {
            foreach (Pawn pawn in PawnsFinder.All_AliveOrDead.ToListSafe())
            {
                if (pawn != null && pawn.Dead)
                    TryAdd(pawn);
            }
        });
        roster.Sort(Compare);
        return roster;
    }

    private static List<T> ToListSafe<T>(this IEnumerable<T> items) => new(items);

    private static void Read(string what, Action read)
    {
        try
        {
            read();
        }
        catch (Exception exception)
        {
            Log.Warning($"[Colony History] Could not read {what} for the ending screen.\n{exception}");
        }
    }

    private static int Compare(EndingColonist a, EndingColonist b)
    {
        if (a.Featured != b.Featured)
            return a.Featured ? -1 : 1;
        if (a.Featured)
        {
            int rank = Rank(a).CompareTo(Rank(b));
            if (rank != 0)
                return rank;
            if (a.hasRoyalTitle && b.hasRoyalTitle && a.royalSeniority != b.royalSeniority)
                return b.royalSeniority.CompareTo(a.royalSeniority);
        }
        int time = b.timeInColony.CompareTo(a.timeInColony);
        return time != 0 ? time : string.CompareOrdinal(a.name, b.name);
    }

    private static int Rank(EndingColonist colonist) => colonist.isLeader ? 0 : colonist.hasRoyalTitle ? 1 : colonist.hasRole ? 2 : 3;

    private static void FillRole(EndingColonist colonist, Pawn pawn)
    {
        if (!ModsConfig.IdeologyActive)
            return;
        try
        {
            Precept_Role? role = FindRole(pawn);
            if (role == null)
                return;
            colonist.hasRole = true;
            colonist.isLeader = role.def != null && role.def.leaderRole;
            string label = role.LabelForPawn(pawn);
            colonist.roleLabel = label.NullOrEmpty() ? role.LabelCap.ToString() : label;
            colonist.roleColor = role.LabelColor;
        }
        catch (Exception)
        {
            // Ideology data can be missing after a wipe
        }
    }

    private static Precept_Role? FindRole(Pawn pawn)
    {
        Precept_Role? role = pawn.Ideo?.GetRole(pawn);
        if (role != null)
            return role;
        IEnumerable<Ideo>? ideos = Faction.OfPlayerSilentFail?.ideos?.AllIdeos;
        if (ideos == null)
            return null;
        foreach (Ideo ideo in ideos)
        {
            role = ideo?.GetRole(pawn);
            if (role != null)
                return role;
        }
        return null;
    }

    private static void FillRoyalTitle(EndingColonist colonist, Pawn pawn)
    {
        if (!ModsConfig.RoyaltyActive || pawn.royalty == null)
            return;
        try
        {
            RoyalTitle? title = pawn.royalty.MostSeniorTitle;
            if (title?.def == null)
                return;
            colonist.hasRoyalTitle = true;
            colonist.royalSeniority = title.def.seniority;
            string label = title.def.GetLabelCapFor(pawn);
            colonist.royalTitleLabel = label.NullOrEmpty() ? title.Label : label;
        }
        catch (Exception)
        {
            // Royalty data can be missing after a wipe
        }
    }

    private static bool IsColonyHuman(Pawn pawn)
    {
        if (pawn.RaceProps == null || !pawn.RaceProps.Humanlike || pawn.IsSubhuman || pawn.IsQuestLodger())
            return false;
        if (IsKidnapped(pawn) || pawn.IsColonist || pawn.IsFreeColonist)
            return true;
        if (!pawn.Dead)
            return false;
        return pawn.Faction == Faction.OfPlayerSilentFail || (pawn.EverSeenByPlayer && TimeInColony(pawn) > 0f);
    }

    public static float TimeInColony(Pawn pawn)
    {
        try
        {
            Pawn_RecordsTracker? records = pawn.records;
            if (records == null)
                return 0f;
            float time = records.GetValue(RecordDefOf.TimeAsColonistOrColonyAnimal);
            if (RecordDefOf.TimeAsChildInColony != null)
                time += records.GetValue(RecordDefOf.TimeAsChildInColony);
            return time;
        }
        catch (Exception)
        {
            return 0f;
        }
    }

    private static string DeathDate(Pawn pawn)
    {
        int abs = pawn.Corpse != null ? Find.TickManager.TicksAbs - pawn.Corpse.Age : pawn.becameWorldPawnTickAbs;
        return abs > 0 ? GenDate.DateFullStringAt(abs, HistoryDates.Place) : "";
    }

    private static bool IncludeWorldPawn(WorldPawns worldPawns, Pawn pawn)
    {
        switch (worldPawns.GetSituation(pawn))
        {
            case WorldPawnSituation.Kidnapped:
            case WorldPawnSituation.CaravanMember:
            case WorldPawnSituation.InTravelingTransportPod:
            case WorldPawnSituation.Teleporting:
                return true;
            case WorldPawnSituation.Dead:
                return pawn.EverSeenByPlayer && TimeInColony(pawn) > 0f;
            default:
                return false;
        }
    }

    private static bool IsKidnapped(Pawn pawn)
    {
        List<Pawn>? kidnapped = Faction.OfPlayerSilentFail?.kidnapped?.KidnappedPawnsListForReading;
        return kidnapped != null && kidnapped.Contains(pawn);
    }

    private static string StatusFor(EndingColonist colonist, bool victory, bool preview)
    {
        if (colonist.dead)
            return colonist.deathCause.NullOrEmpty() ? "ColonyHistory_Status_Dead".Translate() : "ColonyHistory_Status_DiedOf".Translate(colonist.deathCause);
        if (colonist.kidnapped)
            return "ColonyHistory_Status_Kidnapped".Translate();
        if (victory || preview)
            return "ColonyHistory_Status_Survived".Translate();
        if (!colonist.pawn.Spawned && colonist.pawn.MapHeld == null)
            return "ColonyHistory_Status_Away".Translate();
        return "ColonyHistory_Status_Missing".Translate();
    }

    private static string? CauseOfDeath(Pawn pawn)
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
        return lethal.sourceLabel.NullOrEmpty() ? lethal.LabelCap : lethal.sourceLabel.CapitalizeFirst();
    }
}
