using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ColonyHistory;

public partial class ColonyHistoryRecord : GameComponent
{
    private const int MemberScanIntervalTicks = GenDate.TicksPerHour;
    private const int EraCheckIntervalTicks = GenDate.TicksPerDay;

    private static Game? cachedGame;
    private static ColonyHistoryRecord? cached;

    private List<HistoryEntry> entries = new();
    private HashSet<string> knownMembers = new();
    private TechLevel lastEra = TechLevel.Undefined;
    private bool initialized;
    private VictoryScore? victory;

    public ColonyHistoryRecord(Game game)
    {
    }

    public static ColonyHistoryRecord? Instance
    {
        get
        {
            Game? game = Current.Game;
            if (game != cachedGame)
            {
                cachedGame = game;
                cached = game?.GetComponent<ColonyHistoryRecord>();
            }
            return cached;
        }
    }

    public List<HistoryEntry> EntriesForReading => entries;

    public static void ClearCache()
    {
        cachedGame = null;
        cached = null;
    }

    // Fixed at the first victory and never changed after
    public VictoryScore? Victory => victory;

    public void SetVictory(VictoryScore score) => victory ??= score;

    public static void Record(HistoryEntry entry)
    {
        if (!HistoryPawns.Recording)
            return;
        Instance!.entries.Add(entry);
    }

    public void MarkMember(Pawn pawn) => knownMembers.Add(pawn.ThingID);

    public override void StartedNewGame()
    {
        Endings.EndingController.Clear();
        int now = Find.TickManager.TicksGame;
        Map? home = Find.AnyPlayerHomeMap;
        if (home?.Parent != null)
            entries.Add(new HistoryEntry(HistoryCategory.Settlement, SettlementKind.Founded, now) { label = home.Parent.LabelCap });
        lastEra = Faction.OfPlayer.def.techLevel;
        entries.Add(EraEntry(lastEra, now));
        foreach (Pawn pawn in new List<Pawn>(PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction))
        {
            if (!HistoryPawns.IsColonyMember(pawn))
                continue;
            entries.Add(new HistoryEntry(HistoryCategory.Arrival, ArrivalKind.Founder, now).WithPawn(pawn));
            knownMembers.Add(pawn.ThingID);
        }
        initialized = true;
        milestonesSeeded = true;
    }

    public override void LoadedGame()
    {
        Endings.EndingController.Clear();
        if (!initialized)
        {
            Backfill();
            initialized = true;
        }
        SeedMilestones();
        CheckEra();
    }

    public override void GameComponentTick()
    {
        int tick = Find.TickManager.TicksGame;
        if (tick % MemberScanIntervalTicks == 0)
            ScanMembers();
        if (tick % EraCheckIntervalTicks == 0)
        {
            CheckEra();
            CheckMilestones();
        }
    }

    // Catches pawns that join without changing faction: wanderers, quest joiners and births are generated straight into the player faction
    private void ScanMembers()
    {
        int now = Find.TickManager.TicksGame;
        foreach (Pawn pawn in new List<Pawn>(PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction))
        {
            if (!HistoryPawns.IsColonyMember(pawn) || !knownMembers.Add(pawn.ThingID))
                continue;
            bool newborn = pawn.ageTracker.AgeBiologicalTicks <= MemberScanIntervalTicks * 2;
            entries.Add(new HistoryEntry(HistoryCategory.Arrival, newborn ? ArrivalKind.Born : ArrivalKind.Joined, now).WithPawn(pawn));
        }
    }

    private void CheckEra()
    {
        Faction? player = Faction.OfPlayerSilentFail;
        if (player == null)
            return;
        TechLevel current = player.def.techLevel;
        if (current <= lastEra)
            return;
        lastEra = current;
        entries.Add(EraEntry(current, Find.TickManager.TicksGame));
    }

    private static HistoryEntry EraEntry(TechLevel level, int tick)
    {
        return new HistoryEntry(HistoryCategory.Era, level.ToString(), tick) { label = level.ToStringHuman().CapitalizeFirst() };
    }

    public override void ExposeData()
    {
        Scribe_Values.Look(ref initialized, "initialized");
        Scribe_Values.Look(ref lastEra, "lastEra", TechLevel.Undefined);
        Scribe_Collections.Look(ref entries, "entries", LookMode.Deep);
        Scribe_Collections.Look(ref knownMembers, "knownMembers", LookMode.Value);
        Scribe_Deep.Look(ref victory, "victory");
        ExposeMilestones();
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            entries ??= new();
            entries.RemoveAll(e => e == null);
            knownMembers ??= new();
        }
    }
}
