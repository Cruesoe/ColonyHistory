using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyHistory.Endings;

// Fades to black, shows the title card, then opens the chronicle as a book
public class Dialog_Ending : Window
{
    public const string Part = "Colony History endings";
    private const float FadeToBlackSeconds = 2.5f;
    private const float BlackHoldSeconds = 0.5f;
    private const float CardFadeSeconds = 1.2f;
    private const float CardHoldSeconds = 4.5f;
    private const float BookFadeSeconds = 1.2f;
    private const float HintAfterSeconds = 1.5f;
    private const float ButtonRefreshSeconds = 1f;
    private const float Edge = 24f;
    private const float ButtonGap = 18f;

    private const float CardStart = FadeToBlackSeconds + BlackHoldSeconds;
    private const float CardShown = CardStart + CardFadeSeconds;
    private const float BookStart = CardShown + CardHoldSeconds + CardFadeSeconds;

    private static readonly AccessTools.FieldRef<DiaOption, string> OptionText = AccessTools.FieldRefAccess<DiaOption, string>("text");

    // Session lifetime: once the screen fails, endings fall back to vanilla
    public static bool Broken { get; private set; }

    private readonly EndingSnapshot snapshot;
    private readonly PendingCredits? credits;
    private readonly Action draw;
    private readonly BookView book;
    private readonly List<EndingButton> buttons = new();
    private readonly string hint = "ColonyHistory_Card_Continue".Translate();
    private ChoiceLetter? letter;
    private float openedAt = -1f;
    private float buttonsBuiltAt = -1f;
    private Rect inner;

    public Dialog_Ending(EndingSnapshot snapshot, ChoiceLetter? letter, PendingCredits? credits)
    {
        this.snapshot = snapshot;
        this.letter = letter;
        this.credits = credits;
        book = new BookView(snapshot);
        draw = DrawContents;
        forcePause = true;
        absorbInputAroundWindow = true;
        doCloseX = false;
        doCloseButton = false;
        doWindowBackground = false;
        drawShadow = false;
        closeOnClickedOutside = false;
        closeOnAccept = false;
        closeOnCancel = false;
        preventCameraMotion = true;
        onlyOneOfTypeAllowed = true;
        layer = WindowLayer.Super;
        silenceAmbientSound = false;
        ignoreScreenFader = true;
    }

    public override Vector2 InitialSize => new(UI.screenWidth, UI.screenHeight);

    protected override float Margin => 0f;

    private float Since => openedAt < 0f ? 0f : Time.realtimeSinceStartup - openedAt;

    private float OverlayAlpha => Mathf.Clamp01(Since / FadeToBlackSeconds);

    private float CardAlpha
    {
        get
        {
            float since = Since;
            if (since < CardShown)
                return Mathf.Clamp01((since - CardStart) / CardFadeSeconds);
            return Mathf.Clamp01((BookStart - since) / CardFadeSeconds);
        }
    }

    private float BookAlpha => Mathf.Clamp01((Since - BookStart) / BookFadeSeconds);

    private bool BookOpen => BookAlpha >= 0.999f;

    private static Skin S => Skin.Current;

    public void UpdateLetter(ChoiceLetter? next)
    {
        if (next != null)
        {
            letter = next;
            buttonsBuiltAt = -1f;
        }
    }

    public override void PreOpen()
    {
        base.PreOpen();
        if (openedAt < 0f)
            openedAt = Time.realtimeSinceStartup;
        EndingAudio.Volume = 1f - OverlayAlpha;
    }

    public override void PostClose()
    {
        EndingAudio.Volume = 1f;
        base.PostClose();
    }

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        EndingAudio.Volume = 1f - OverlayAlpha;
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (Since < BookStart && Event.current.type is EventType.MouseDown or EventType.KeyDown)
        {
            SkipTo(Since < CardShown ? CardShown : BookStart);
            Event.current.Use();
        }
        Widgets.DrawBoxSolid(inRect, new Color(0f, 0f, 0f, OverlayAlpha));
        if (Since < CardStart)
            return;
        if (Broken)
        {
            FallBack();
            return;
        }
        if (Since < BookStart)
        {
            TitleCard.Draw(inRect, snapshot, Since > CardShown + HintAfterSeconds ? hint : "");
            Veil(inRect, CardAlpha);
            return;
        }
        if (S.Failed(Part))
            Skin.FallBack(null);
        inner = inRect;
        try
        {
            if (!S.Run(Part, draw))
                Skin.FallBack(null);
        }
        catch (Exception ex) when (Skin.Themed)
        {
            Skin.FallBack(ex);
        }
        catch (Exception ex)
        {
            Log.Error("[Colony History] The ending screen failed; the game's own letter or credits take over: " + ex);
            FallBack();
            return;
        }
        Veil(inRect, BookAlpha);
    }

    private void SkipTo(float at) => openedAt = Time.realtimeSinceStartup - at;

    private static void Veil(Rect rect, float alpha)
    {
        if (alpha < 1f)
            Widgets.DrawBoxSolid(rect, new Color(0f, 0f, 0f, 1f - alpha));
    }

    // If the screen breaks, the game's own letter or credits take over
    private void FallBack()
    {
        Broken = true;
        Close(doCloseSound: false);
        if (letter != null)
            letter.OpenLetter();
        else if (credits != null)
            EndingController.PlayCredits(credits);
    }

    private void DrawContents()
    {
        Rect footer = new(inner.x, inner.yMax - Edge - Skin.FooterHeight, inner.width, Skin.FooterHeight);
        Rect area = new(inner.x + Edge, inner.y + Edge, inner.width - Edge * 2f, footer.y - ButtonGap - inner.y - Edge);
        book.Draw(area, BookOpen);
        Buttons(footer);
    }

    private void Buttons(Rect footer)
    {
        if (buttonsBuiltAt < 0f || Time.realtimeSinceStartup - buttonsBuiltAt > ButtonRefreshSeconds)
            BuildButtons();
        if (buttons.Count == 0)
            return;
        float gap = 8f;
        float total = -gap;
        for (int i = 0; i < buttons.Count; i++)
            total += ButtonWidth(buttons[i]) + gap;
        float x = Mathf.Round(footer.center.x - total / 2f);
        for (int i = 0; i < buttons.Count; i++)
        {
            EndingButton button = buttons[i];
            float width = ButtonWidth(button);
            Rect rect = new(x, footer.y, width, footer.height);
            bool enabled = button.enabled && BookOpen;
            if (S.Button(rect, button.label, button.icon, button.raised ? S.Green : S.Gray, enabled, button.tip, button.label, false, button.raised))
            {
                Action? action = button.action;
                bool keepOpen = button.keepOpen;
                S.Later(() =>
                {
                    if (!keepOpen)
                        Close();
                    action?.Invoke();
                });
            }
            x += width + gap;
        }
    }

    private static float ButtonWidth(EndingButton button) => Mathf.Max(Skin.FooterButtonWidth, S.ButtonWidth(button.label, button.icon != null) + 16f);

    private void BuildButtons()
    {
        buttonsBuiltAt = Time.realtimeSinceStartup;
        buttons.Clear();
        buttons.Add(new EndingButton
        {
            label = "ColonyHistory_Button_Export".Translate(),
            tip = "ColonyHistory_Button_ExportTip".Translate(),
            keepOpen = true,
            action = () => ChronicleExport.Export(snapshot),
        });
        if (snapshot.victory)
        {
            buttons.Add(new EndingButton
            {
                label = "ColonyHistory_Button_Credits".Translate(),
                icon = Views.HistoryLooks.CreditsTex,
                raised = true,
                enabled = credits != null,
                action = credits == null ? null : () => EndingController.PlayCredits(credits),
            });
            if (credits == null || !credits.exitToMainMenu)
                buttons.Add(new EndingButton { label = "ColonyHistory_Button_KeepPlaying".Translate(), icon = Views.HistoryLooks.PlayTex });
            else
                buttons.Add(new EndingButton { label = "GameOverMainMenu".Translate(), icon = Views.HistoryLooks.MainMenuTex, action = GenScene.GoToMainMenu });
            return;
        }
        if (letter == null)
        {
            buttons.Add(new EndingButton { label = "CloseButton".Translate(), raised = true });
            return;
        }
        foreach (DiaOption option in letter.Choices)
        {
            buttons.Add(new EndingButton
            {
                label = OptionText(option),
                enabled = !option.disabled,
                tip = option.disabled ? option.disabledReason : null,
                action = option.action,
            });
        }
    }
}
