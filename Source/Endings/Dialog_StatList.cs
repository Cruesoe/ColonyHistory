using System.Collections.Generic;
using ColonyHistory.Views;
using UnityEngine;
using Verse;

namespace ColonyHistory.Endings;

// What lies behind one of the colony's stats on the ending screen: its entries, or the colonists it counts
public class Dialog_StatList : HistoryPopup
{
    private const float PersonHeight = 30f;

    private readonly EndingStat stat;
    private readonly EndingSnapshot snapshot;
    private readonly TimelineList timeline = new(inPlay: false);
    private readonly List<TimelineRow> rows = new();
    private readonly string emptyText = "ColonyHistory_Empty".Translate();
    private Vector2 scroll;

    public Dialog_StatList(EndingStat stat, EndingSnapshot snapshot)
    {
        this.stat = stat;
        this.snapshot = snapshot;
        if (stat.entries != null)
            Timeline.Build(stat.entries, new TimelineFilter { newestFirst = false }, snapshot.eras, rows, new int[HistoryLooks.Categories.Length]);
        AsDialog();
        // Above the ending screen, which is on the super layer
        layer = WindowLayer.Super;
        closeOnClickedOutside = true;
    }

    public override Vector2 InitialSize => new(640f, 600f);

    protected override string Part => "Colony History";

    protected override Texture2D? TitleIcon => stat.icon;

    protected override string Title => stat.listTitle;

    protected override void Contents(Rect body)
    {
        if (stat.people == null)
        {
            timeline.Draw(body, rows, emptyText);
            return;
        }
        Skin s = Skin.Current;
        List<StatPerson> people = stat.people;
        Rect view = s.BeginScroll(body, ref scroll, people.Count * PersonHeight);
        for (int i = 0; i < people.Count; i++)
        {
            StatPerson person = people[i];
            Rect row = new(0f, i * PersonHeight, view.width, PersonHeight - 2f);
            float hover = s.ListRow(row, false, i % 2 == 1, s.Gray);
            s.LabelTruncated(new Rect(row.x + 8f, row.y, row.width * 0.5f - 8f, row.height), person.name, TextAnchor.MiddleLeft, Color.Lerp(s.TextBright, Color.white, hover));
            s.LabelTruncated(new Rect(row.x + row.width * 0.5f, row.y, row.width * 0.5f - 8f, row.height), person.status, TextAnchor.MiddleRight, person.colonist?.dead == true ? s.TextRed : s.TextDim);
            if (person.colonist != null && Widgets.ButtonInvisible(row))
            {
                EndingColonist clicked = person.colonist;
                s.Later(() => Find.WindowStack.Add(new Dialog_ColonistStory(ColonistStory.Build(clicked, snapshot.colonists, snapshot.eras))));
            }
        }
        s.EndScroll();
    }
}
