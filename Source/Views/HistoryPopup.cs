using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyHistory.Views;

// A popup over the history or an ending screen, framed by the current skin
public abstract class HistoryPopup : Window
{
    private readonly Action draw;
    private readonly Action close;
    private Rect inner;
    private float openedAt;
    private bool dialog;

    protected HistoryPopup()
    {
        draw = Draw;
        close = () => Close();
        layer = WindowLayer.Super;
        doWindowBackground = false;
        drawShadow = false;
        closeOnClickedOutside = true;
        doCloseX = false;
        doCloseButton = false;
    }

    protected override float Margin => 0f;

    protected abstract string Part { get; }

    protected abstract Texture2D? TitleIcon { get; }

    protected abstract string Title { get; }

    private float Age => Skin.Current.Animates ? Skin.Current.Now - openedAt : float.MaxValue;

    protected void AsDialog()
    {
        dialog = true;
        layer = WindowLayer.Dialog;
        forcePause = true;
        absorbInputAroundWindow = true;
        draggable = true;
        soundAppear = SoundDefOf.InfoCard_Open;
        soundClose = SoundDefOf.InfoCard_Close;
    }

    public override void PostOpen()
    {
        base.PostOpen();
        openedAt = Skin.Current.Now;
    }

    public sealed override void DoWindowContents(Rect inRect)
    {
        inner = inRect;
        if (Skin.Current.Failed(Part))
            Skin.FallBack(null);
        try
        {
            if (!Skin.Current.Run(Part, draw))
                Skin.FallBack(null);
        }
        catch (Exception ex) when (Skin.Themed)
        {
            Skin.FallBack(ex);
        }
        catch (Exception ex)
        {
            Log.Error("[Colony History] " + GetType().Name + " failed and was closed: " + ex);
            Close(doCloseSound: false);
        }
    }

    private void Draw()
    {
        Rect body = Skin.Current.PopupFrame(inner, TitleIcon, Title, dialog, close, Age);
        Contents(body);
    }

    protected abstract void Contents(Rect body);
}
