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
}
