using System;
using System.Collections.Generic;
using System.Linq;
using ColonyHistory.Views;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyHistory.Endings;

// The colony's primary ideoligion as it stood at the end: memes, precepts, roles, rituals and the rest
public class Dialog_Ideoligion : HistoryPopup
{
    private const float IconSize = 96f;

    private readonly Ideo ideo;
    private readonly string facts;
    private readonly List<(string title, List<IdeoLine> lines)> sections = new();
    private Vector2 scroll;
    private float height;

    private class IdeoLine
    {
        public string label = "";
        public string value = "";
        public Func<string>? tip;
    }

    public Dialog_Ideoligion(Ideo ideo)
    {
        this.ideo = ideo;
        List<string> parts = new();
        if (ideo.culture != null)
            parts.Add("ColonyHistory_Ideo_Culture".Translate(ideo.culture.LabelCap));
        if (!ideo.memberName.NullOrEmpty())
            parts.Add("ColonyHistory_Ideo_Members".Translate(ideo.MemberNamePlural.CapitalizeFirst()));
        facts = string.Join(" · ", parts);
        Build();
        AsDialog();
        // Above the ending screen, which is on the super layer
        layer = WindowLayer.Super;
        closeOnClickedOutside = true;
    }

    public override Vector2 InitialSize => new(Mathf.Min(760f, UI.screenWidth - 60f), Mathf.Min(720f, UI.screenHeight - 60f));

    protected override string Part => Dialog_Ending.Part;

    protected override Texture2D? TitleIcon => ideo.Icon;

    protected override string Title => ideo.name ?? "";

    private static Skin S => Skin.Current;

    private void Build()
    {
        List<IdeoLine> memes = new();
        foreach (MemeDef meme in ideo.memes.OrderBy(m => m.category == MemeCategory.Structure ? 0 : 1))
        {
            string description = meme.description;
            memes.Add(new IdeoLine
            {
                label = meme.LabelCap,
                value = meme.category == MemeCategory.Structure ? "ColonyHistory_Ideo_Structure".Translate().ToString() : "",
                tip = () => description,
            });
        }
        List<IdeoLine> precepts = new();
        List<IdeoLine> roles = new();
        List<IdeoLine> rituals = new();
        List<IdeoLine> other = new();
        foreach (Precept precept in ideo.PreceptsListForReading)
        {
            if (!precept.def.visible)
                continue;
            Precept captured = precept;
            Func<string> tip = () => captured.DescriptionForTip;
            switch (precept)
            {
                case Precept_Role role:
                    string holders = string.Join(", ", role.ChosenPawns().Where(p => p != null).Select(p => p.LabelShortCap));
                    roles.Add(new IdeoLine { label = role.LabelCap, value = holders.NullOrEmpty() ? "ColonyHistory_Ideo_Vacant".Translate().ToString() : holders, tip = tip });
                    break;
                case Precept_Ritual ritual:
                    rituals.Add(new IdeoLine { label = ritual.LabelCap, value = ritual.UIInfoFirstLine, tip = tip });
                    break;
                default:
                    (precept.GetType() == typeof(Precept) ? precepts : other).Add(new IdeoLine { label = precept.UIInfoFirstLine, value = precept.UIInfoSecondLine, tip = tip });
                    break;
            }
        }
        Add("ColonyHistory_Ideo_Memes", memes);
        Add("ColonyHistory_Ideo_Precepts", precepts);
        Add("ColonyHistory_Ideo_Roles", roles);
        Add("ColonyHistory_Ideo_Rituals", rituals);
        Add("ColonyHistory_Ideo_Other", other);
    }

    private void Add(string key, List<IdeoLine> lines)
    {
        if (lines.Count > 0)
            sections.Add((key.Translate(), lines));
    }

    protected override void Contents(Rect body)
    {
        Rect view = S.BeginScroll(body, ref scroll, height);
        float width = view.width;
        Rect icon = new((width - IconSize) / 2f, 0f, IconSize, IconSize);
        GUI.color = ideo.Color;
        GUI.DrawTexture(icon, ideo.Icon);
        GUI.color = Color.white;
        float y = icon.yMax + 6f;
        if (!facts.NullOrEmpty())
        {
            S.Label(new Rect(0f, y, width, 24f), facts, TextAnchor.MiddleCenter, S.TextDim);
            y += 28f;
        }
        if (!ideo.description.NullOrEmpty())
            S.Wrapped(ref y, 0f, width, ideo.description, S.TextBright);
        for (int i = 0; i < sections.Count; i++)
        {
            y += 10f;
            S.Section(ref y, 0f, width, sections[i].title);
            List<IdeoLine> lines = sections[i].lines;
            for (int j = 0; j < lines.Count; j++)
                S.StatLine(ref y, 0f, width, null, lines[j].label, lines[j].value, tooltip: lines[j].tip);
        }
        height = y + 4f;
        S.EndScroll();
    }
}
