using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ColonyHistory;

public class HistoryEntry : IExposable
{
    public const int Undated = -1;

    // Game ticks (TicksGame), or Undated
    public int tick = Undated;
    public HistoryCategory category;
    public string? kind;
    public string? label;
    public string? text;
    public string? detail;
    // Raid points, wealth or population reached, or the victory score
    public float value;
    public List<string> pawnNames = new();
    public List<string> pawnIds = new();
    public bool reconstructed;

    public HistoryEntry()
    {
    }

    public HistoryEntry(HistoryCategory category, string? kind, int tick)
    {
        this.category = category;
        this.kind = kind;
        this.tick = tick;
    }

    public HistoryEntry WithPawn(Pawn? pawn)
    {
        if (pawn != null)
        {
            pawnNames.Add(HistoryPawns.NameOf(pawn));
            pawnIds.Add(pawn.ThingID);
        }
        return this;
    }

    public bool Dated => tick != Undated;

    public string Describe()
    {
        string first = pawnNames.Count > 0 ? pawnNames[0] : "";
        string second = pawnNames.Count > 1 ? pawnNames[1] : "";
        return category switch
        {
            HistoryCategory.Letter or HistoryCategory.Message => label ?? "",
            HistoryCategory.Research => first.Length > 0
                ? "ColonyHistory_ResearchBy".Translate(label ?? kind ?? "", first).Resolve()
                : "ColonyHistory_Research".Translate(label ?? kind ?? "").Resolve(),
            HistoryCategory.Era => "ColonyHistory_Era".Translate(label ?? kind ?? "").Resolve(),
            HistoryCategory.Death => detail.NullOrEmpty()
                ? "ColonyHistory_Death".Translate(first).Resolve()
                : "ColonyHistory_DeathCause".Translate(first, detail).Resolve(),
            HistoryCategory.Arrival => ("ColonyHistory_Arrival_" + kind).Translate(first, detail ?? "").Resolve(),
            HistoryCategory.Departure => ("ColonyHistory_Departure_" + kind).Translate(first, detail ?? "").Resolve(),
            HistoryCategory.Relationship => ("ColonyHistory_Relationship_" + kind).Translate(first, second).Resolve(),
            HistoryCategory.Settlement => ("ColonyHistory_Settlement_" + kind).Translate(label ?? "").Resolve(),
            HistoryCategory.Raid => label.NullOrEmpty()
                ? "ColonyHistory_RaidUnknown".Translate().Resolve()
                : "ColonyHistory_Raid".Translate(label).Resolve(),
            HistoryCategory.Milestone => kind == MilestoneKind.Wealth
                ? "ColonyHistory_Milestone_Wealth".Translate(value.ToStringMoney()).Resolve()
                : "ColonyHistory_Milestone_Population".Translate((int)value).Resolve(),
            HistoryCategory.Ending => ("ColonyHistory_Ending_" + kind).Translate(first).Resolve(),
            _ => label ?? "",
        };
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref tick, "tick", Undated);
        Scribe_Values.Look(ref category, "category");
        Scribe_Values.Look(ref kind, "kind");
        Scribe_Values.Look(ref label, "label");
        Scribe_Values.Look(ref text, "text");
        Scribe_Values.Look(ref detail, "detail");
        Scribe_Values.Look(ref value, "value");
        Scribe_Collections.Look(ref pawnNames, "pawnNames", LookMode.Value);
        Scribe_Collections.Look(ref pawnIds, "pawnIds", LookMode.Value);
        Scribe_Values.Look(ref reconstructed, "reconstructed");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            pawnNames ??= new();
            pawnIds ??= new();
        }
    }
}
