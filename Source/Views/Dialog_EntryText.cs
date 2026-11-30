using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace ColonyHistory.Views;

public class Dialog_EntryText : ThemedPopup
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

    protected override void Contents(Rect inRect)
    {
        Rect body = TitleBar(inRect, HistoryLooks.Icon(entry.category), text.text, null, null);
        float width = body.width - Theme.ScrollBarRoom;
        if (bodyHeight < 0f)
        {
            Text.Font = GameFont.Small;
            bodyHeight = Text.CalcHeight(text.tipBody, width) + 8f;
        }
        Rect view = Theme.BeginScroll(body, ref scroll, bodyHeight);
        float y = 0f;
        CoreWidgets.Wrapped(ref y, 0f, view.width, text.tipBody, Theme.TextBright);
        Theme.EndScroll();
    }
}
