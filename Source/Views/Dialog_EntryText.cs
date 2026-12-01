using UnityEngine;
using Verse;

namespace ColonyHistory.Views;

public class Dialog_EntryText : HistoryPopup
{
    private readonly HistoryEntry entry;
    private readonly EntryText text;
    private Vector2 scroll;
    private float bodyHeight = -1f;

    public Dialog_EntryText(HistoryEntry entry)
    {
        this.entry = entry;
        text = EntryText.Of(entry);
        AsDialog();
        // Above the ending screen, which is on the super layer
        layer = WindowLayer.Super;
        closeOnClickedOutside = true;
    }

    public override Vector2 InitialSize => new(560f, 440f);

    protected override string Part => "Colony History";

    protected override Texture2D? TitleIcon => HistoryLooks.Icon(entry.category);

    protected override string Title => text.text;

    protected override void Contents(Rect body)
    {
        Skin s = Skin.Current;
        float width = body.width - Skin.ScrollBarRoom;
        if (bodyHeight < 0f)
        {
            Text.Font = GameFont.Small;
            bodyHeight = Text.CalcHeight(text.tipBody, width) + 8f;
        }
        Rect view = s.BeginScroll(body, ref scroll, bodyHeight);
        float y = 0f;
        s.Wrapped(ref y, 0f, view.width, text.tipBody, s.TextBright);
        s.EndScroll();
    }
}
