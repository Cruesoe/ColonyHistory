using System;
using ColonyHistory.Views;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace ColonyHistory.Endings;

public class Dialog_ColonistStory : ThemedPopup
{
    private const float ColumnWidth = 270f;
    private const float PortraitSize = 128f;
    private const float Gap = 12f;

    private readonly ColonistStory story;
    private readonly TimelineList timeline = new(inPlay: false);
    private readonly string backstoryTitle = "ColonyHistory_Section_Backstory".Translate();
    private readonly string traitsTitle = "ColonyHistory_Section_Traits".Translate();
    private readonly string skillsTitle = "ColonyHistory_Section_Skills".Translate();
    private readonly string relationsTitle = "ColonyHistory_Section_Relations".Translate();
    private readonly string deedsTitle = "ColonyHistory_Section_Deeds".Translate();
    private readonly string storyTitle = "ColonyHistory_Section_TheirStory".Translate();
    private readonly string childhoodLabel = "ColonyHistory_Childhood".Translate();
    private readonly string adulthoodLabel = "ColonyHistory_Adulthood".Translate();
    private readonly string emptyText = "ColonyHistory_NoPersonalEntries".Translate();
    private readonly string[] levels = new string[21];
    private Vector2 leftScroll;
    private float leftHeight;
    private Vector2 middleScroll;
    private float middleHeight;

    public Dialog_ColonistStory(ColonistStory story)
    {
        this.story = story;
        for (int i = 0; i < levels.Length; i++)
            levels[i] = i.ToString();
        AsDialog();
        // Above the ending screen, which is on the super layer
        layer = WindowLayer.Super;
        closeOnClickedOutside = true;
    }

    public override Vector2 InitialSize => new(Mathf.Min(1040f, UI.screenWidth - 60f), Mathf.Min(680f, UI.screenHeight - 60f));

    protected override string Part => Dialog_Ending.Part;

    protected override void Contents(Rect inRect)
    {
        Rect body = TitleBar(inRect, HistoryLooks.ColonistsTex, story.fullName, null, null);
        Rect left = new(body.x, body.y, ColumnWidth, body.height);
        Rect middle = new(left.xMax + Gap, body.y, ColumnWidth, body.height);
        Rect right = new(middle.xMax + Gap, body.y, body.xMax - middle.xMax - Gap, body.height);
        Left(left);
        Middle(middle);
        Rect list = CoreWidgets.Panel(right, storyTitle, HistoryLooks.TimelineTex);
        timeline.Draw(list, story.rows, emptyText);
    }

    private void Left(Rect rect)
    {
        Rect view = Theme.BeginScroll(rect, ref leftScroll, leftHeight);
        float width = view.width;
        Rect slot = new((width - PortraitSize) / 2f, 0f, PortraitSize, PortraitSize);
        EndingColonist colonist = story.colonist;
        try
        {
            CoreWidgets.Portrait(slot, colonist.pawn, colonist.dead ? Theme.HighlightRed : colonist.Featured ? colonist.HonorColor : Theme.HighlightGray);
        }
        catch (Exception)
        {
            // A wiped pawn's portrait can fail to render; the rest of the page still shows
        }
        float y = slot.yMax + 8f;
        for (int i = 0; i < story.facts.Count; i++)
            CoreWidgets.Wrapped(ref y, 0f, width, story.facts[i], i == 0 && colonist.Featured ? colonist.HonorColor : Theme.TextBright);
        if (!story.childhood.NullOrEmpty() || !story.adulthood.NullOrEmpty())
        {
            y += 8f;
            CoreWidgets.Section(ref y, 0f, width, backstoryTitle);
            if (!story.childhood.NullOrEmpty())
                Theme.StatLine(ref y, 0f, width, null, childhoodLabel, story.childhood);
            if (!story.adulthood.NullOrEmpty())
                Theme.StatLine(ref y, 0f, width, null, adulthoodLabel, story.adulthood);
        }
        if (!story.traits.NullOrEmpty())
        {
            y += 8f;
            CoreWidgets.Section(ref y, 0f, width, traitsTitle);
            CoreWidgets.Wrapped(ref y, 0f, width, story.traits, Theme.TextBright);
        }
        leftHeight = y + 4f;
        Theme.EndScroll();
    }

    private void Middle(Rect rect)
    {
        Rect view = Theme.BeginScroll(rect, ref middleScroll, middleHeight);
        float width = view.width;
        float y = 0f;
        if (story.skills.Count > 0)
        {
            CoreWidgets.Section(ref y, 0f, width, skillsTitle);
            for (int i = 0; i < story.skills.Count; i++)
                Skill(ref y, width, story.skills[i]);
        }
        if (story.relations.Count > 0)
        {
            y += 8f;
            CoreWidgets.Section(ref y, 0f, width, relationsTitle);
            for (int i = 0; i < story.relations.Count; i++)
            {
                StoryLine line = story.relations[i];
                Theme.StatLine(ref y, 0f, width, null, line.label, line.value, line.colonist?.dead == true ? Theme.TextRed : Color.white);
            }
        }
        if (story.deeds.Count > 0)
        {
            y += 8f;
            CoreWidgets.Section(ref y, 0f, width, deedsTitle);
            for (int i = 0; i < story.deeds.Count; i++)
                Theme.StatLine(ref y, 0f, width, null, story.deeds[i].label, story.deeds[i].value);
        }
        middleHeight = y + 4f;
        Theme.EndScroll();
    }

    private void Skill(ref float y, float width, StorySkill skill)
    {
        Rect row = new(0f, y, width, 24f);
        Rect passion = new(row.xMax - 18f, row.y + 3f, 18f, 18f);
        if (skill.passion == Passion.Minor)
            CoreWidgets.DrawIcon(passion, SkillUI.PassionMinorIcon);
        else if (skill.passion == Passion.Major)
            CoreWidgets.DrawIcon(passion, SkillUI.PassionMajorIcon);
        Rect label = new(row.x, row.y, 110f, row.height);
        Theme.LabelTruncated(label, skill.label, TextAnchor.MiddleLeft, skill.disabled ? Theme.TextFaint : Theme.TextBright);
        Rect bar = new(label.xMax + 4f, row.y + 8f, passion.x - label.xMax - 36f, 8f);
        if (!skill.disabled)
        {
            Theme.Bar(bar, Mathf.Clamp01(skill.level / 20f), Theme.HighlightBlue);
            Theme.Label(new Rect(bar.xMax + 4f, row.y, 26f, row.height), levels[Mathf.Clamp(skill.level, 0, 20)], TextAnchor.MiddleRight, Color.white);
        }
        y += 26f;
    }
}
