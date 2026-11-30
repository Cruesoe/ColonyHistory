using UnityEngine;
using Verse;

namespace ColonyHistory.Endings;

public class EndingColonist
{
    public static readonly Color RoyalColor = new(0.90f, 0.75f, 0.28f);

    public Pawn pawn = null!;
    public string name = "";
    public string status = "";
    public string roleLabel = "";
    public Color roleColor = Color.white;
    public bool hasRole;
    public bool isLeader;
    public bool hasRoyalTitle;
    public string royalTitleLabel = "";
    public int royalSeniority;
    public bool dead;
    public bool kidnapped;
    public float timeInColony;
    public string deathDate = "";
    public string deathCause = "";

    public bool Featured => hasRole || hasRoyalTitle;

    public Color HonorColor => hasRoyalTitle ? RoyalColor : roleColor;

    public string HonorLabel
    {
        get
        {
            if (hasRoyalTitle && !royalTitleLabel.NullOrEmpty() && hasRole && !roleLabel.NullOrEmpty())
                return royalTitleLabel + ", " + roleLabel;
            return hasRoyalTitle && !royalTitleLabel.NullOrEmpty() ? royalTitleLabel : roleLabel;
        }
    }
}
