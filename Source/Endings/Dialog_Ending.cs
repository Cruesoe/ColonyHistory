using System;
using System.Collections.Generic;
using ColonyHistory.Views;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyHistory.Endings;

public class Dialog_Ending : Window
{
    public const string Part = "Colony History endings";
    private const float FadeToBlackSeconds = 2.5f;
    private const float BlackHoldSeconds = 0.4f;
    private const float FadeInSeconds = 1.15f;
    private const float ButtonRefreshSeconds = 1f;
    private const float MaxWidth = 1240f;
    private const float MaxHeight = 820f;
    private const float TitleHeight = 40f;
    private const float Pad = 10f;
    private const float SummaryWidth = 360f;
    private const float MomentStep = 32f;
    private const float CardWidth = 132f;
    private const float CardHeight = 178f;
    private const float PortraitSize = 100f;
    private const float EraBandHeight = 30f;

    private static readonly AccessTools.FieldRef<DiaOption, string> OptionText = AccessTools.FieldRefAccess<DiaOption, string>("text");

    // Session lifetime: once the screen fails, endings fall back to vanilla
    public static bool Broken { get; private set; }

    private readonly EndingSnapshot snapshot;
    private readonly PendingCredits? credits;
    private readonly Action draw;
    private readonly TimelineList timeline = new(inPlay: false);
    private readonly List<EndingButton> buttons = new();
    private readonly string[] pageLabels;
    private readonly string[] pageIconNames = { "book-open", "users", "list" };
    private readonly Texture[] pageIcons = new Texture[3];
    private readonly string[] pageTips;
    private readonly Func<string>[] statTips;
    private readonly string scoreText;
    private readonly string scoreTitle = "ColonyHistory_Score".Translate();
    private readonly string emptyText = "ColonyHistory_Empty".Translate();
    private readonly string noMoments = "ColonyHistory_NoMoments".Translate();
    private readonly string noColonists = "ColonyHistory_NoColonists".Translate();
    private readonly List<(string label, string value, Color color)> scoreLines = new();
    private ChoiceLetter? letter;
    private float openedAt = -1f;
    private float buttonsBuiltAt = -1f;
    private int page;
    private Vector2 summaryScroll;
    private float summaryHeight;
    private Vector2 storyScroll;
    private Vector2 colonistScroll;
    private Rect inner;

    public Dialog_Ending(EndingSnapshot snapshot, ChoiceLetter? letter, PendingCredits? credits)
    {
        this.snapshot = snapshot;
        this.letter = letter;
        this.credits = credits;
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
        pageLabels = new string[] { "ColonyHistory_Page_Story".Translate(), "ColonyHistory_Page_Colonists".Translate(snapshot.colonists.Count), "ColonyHistory_Page_Timeline".Translate() };
        pageTips = new string[] { "ColonyHistory_Page_StoryTip".Translate(), "ColonyHistory_Page_ColonistsTip".Translate(), "ColonyHistory_Page_TimelineTip".Translate() };
        statTips = new Func<string>[snapshot.stats.Count];
        for (int i = 0; i < snapshot.stats.Count; i++)
        {
            string tip = snapshot.stats[i].tip;
            statTips[i] = () => tip;
        }
        scoreText = "";
        if (snapshot.score != null)
            scoreText = BuildScore(snapshot.score);
    }

    public override Vector2 InitialSize => new(UI.screenWidth, UI.screenHeight);

    protected override float Margin => 0f;

    private float Since => openedAt < 0f ? 0f : Time.realtimeSinceStartup - openedAt;

    private float OverlayAlpha => Mathf.Clamp01(Since / FadeToBlackSeconds);

    private float ContentAlpha => Mathf.Clamp01((Since - FadeToBlackSeconds - BlackHoldSeconds) / FadeInSeconds);

    private bool FadeFinished => ContentAlpha >= 0.999f;

    private static Skin S => Skin.Current;

    private float Age => S.Animates ? Mathf.Max(0f, Since - FadeToBlackSeconds - BlackHoldSeconds) : float.MaxValue;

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
        if (!FadeFinished && Event.current.type is EventType.MouseDown or EventType.KeyDown)
        {
            openedAt = Time.realtimeSinceStartup - FadeToBlackSeconds - BlackHoldSeconds - FadeInSeconds;
            Event.current.Use();
        }
        Widgets.DrawBoxSolid(inRect, new Color(0f, 0f, 0f, OverlayAlpha));
        if (ContentAlpha <= 0.001f)
            return;
        if (Broken)
        {
            FallBack();
            return;
        }
        if (S.Failed(Part))
            Skin.FallBack(null);
        inner = inRect;
        Skin fading = S;
        bool faded = fading.Fade(ContentAlpha);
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
        finally
        {
            fading.Fade(1f);
        }
        if (!faded && ContentAlpha < 1f)
            Widgets.DrawBoxSolid(inRect, new Color(0f, 0f, 0f, 1f - ContentAlpha));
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
        float width = Mathf.Min(MaxWidth, inner.width - 80f);
        float height = Mathf.Min(MaxHeight, inner.height - 80f);
        Rect panel = new(Mathf.Round((inner.width - width) / 2f), Mathf.Round((inner.height - height) / 2f), width, height);
        S.WindowBackground(panel, true, ContentAlpha);
        Rect title = new(panel.x, panel.y, panel.width, TitleHeight);
        Rect room = S.TitleBar(title, snapshot.victory ? HistoryLooks.ScoreTex : HistoryLooks.LostTex, snapshot.heading, Age, null);
        S.LabelTruncated(new Rect(room.x + 16f, room.y, room.width - 26f, room.height), snapshot.colonyName, TextAnchor.MiddleRight, S.TextDim, GameFont.Medium);
        Rect body = new(panel.x + Pad, title.yMax + Pad, panel.width - Pad * 2f, panel.yMax - title.yMax - Pad * 2f);
        Rect footer = S.Footer(body, out Rect rest);
        Summary(new Rect(rest.x, rest.y, SummaryWidth, rest.height));
        Pages(new Rect(rest.x + SummaryWidth + Pad, rest.y, rest.width - SummaryWidth - Pad, rest.height));
        Buttons(footer);
    }

    private void Summary(Rect rect)
    {
        Rect body = S.Panel(rect, snapshot.colonyName, HistoryLooks.StatsTex);
        Rect view = S.BeginScroll(body, ref summaryScroll, summaryHeight);
        float y = 0f;
        float width = view.width;
        if (!snapshot.subtitle.NullOrEmpty())
        {
            S.Wrapped(ref y, 0f, width, snapshot.subtitle, S.TextBright);
            y += 6f;
        }
        S.Wrapped(ref y, 0f, width, snapshot.lasted, S.TextDim);
        y += 10f;
        for (int i = 0; i < snapshot.stats.Count; i++)
        {
            EndingStat stat = snapshot.stats[i];
            S.StatLine(ref y, 0f, width, stat.icon, stat.label, stat.value, tooltip: statTips[i]);
        }
        if (snapshot.score != null)
        {
            y += 10f;
            S.Section(ref y, 0f, width, scoreTitle);
            S.Label(new Rect(0f, y, width, 40f), scoreText, TextAnchor.MiddleCenter, S.TextYellow, GameFont.Medium);
            y += 44f;
            for (int i = 0; i < scoreLines.Count; i++)
                S.StatLine(ref y, 0f, width, null, scoreLines[i].label, scoreLines[i].value, scoreLines[i].color);
        }
        summaryHeight = y + 4f;
        S.EndScroll();
    }

    private string BuildScore(VictoryScore score)
    {
        string Points(int points) => (points >= 0 ? "+" : "") + points.ToString("N0");
        string Factor(float factor) => "×" + factor.ToString("0.##");
        scoreLines.Add(("ColonyHistory_Score_Base".Translate(), Points(VictoryScore.BasePoints), Color.white));
        scoreLines.Add(("ColonyHistory_Score_Speed".Translate(score.Years.ToString("0.#")), Points(score.speedPoints), S.TextGreen));
        scoreLines.Add(("ColonyHistory_Score_Survivors".Translate(score.survivors), Points(score.survivorPoints), S.TextGreen));
        scoreLines.Add(("ColonyHistory_Score_Deaths".Translate(score.deaths), Points(-score.deathPoints), score.deathPoints > 0 ? S.TextRed : S.TextDim));
        scoreLines.Add(("ColonyHistory_Score_Difficulty".Translate(score.difficulty), Factor(score.difficultyFactor), Color.white));
        scoreLines.Add(("ColonyHistory_Score_Storyteller".Translate(score.storyteller), Factor(score.storytellerFactor), Color.white));
        if (score.permadeath)
            scoreLines.Add(("ColonyHistory_Score_Commitment".Translate(), Factor(score.commitmentFactor), Color.white));
        return score.total.ToString("N0");
    }

    private void Pages(Rect rect)
    {
        Rect tabs = new(rect.x, rect.y, rect.width, S.TabHeight);
        for (int i = 0; i < pageIcons.Length; i++)
            pageIcons[i] = S.Icon(pageIconNames[i])!;
        int picked = S.PageTabs(tabs, pageLabels, pageIcons, pageTips, page);
        if (picked >= 0)
            page = picked;
        Rect area = new(rect.x, tabs.yMax + 6f, rect.width, rect.yMax - tabs.yMax - 6f);
        switch (page)
        {
            case 0:
                Story(area);
                break;
            case 1:
                Colonists(area);
                break;
            default:
                Rect list = S.Panel(area, pageLabels[2], HistoryLooks.TimelineTex);
                timeline.Draw(list, snapshot.rows, emptyText);
                break;
        }
    }

    private void Story(Rect rect)
    {
        Rect body = S.Panel(rect, pageLabels[0], HistoryLooks.StoryTex);
        Rect band = new(body.x, body.y, body.width, EraBandHeight);
        EraBand(band);
        Rect list = new(body.x, band.yMax + 8f, body.width, body.yMax - band.yMax - 8f);
        if (snapshot.moments.Count == 0)
        {
            S.Empty(list, noMoments);
            return;
        }
        Rect view = S.BeginScroll(list, ref storyScroll, snapshot.moments.Count * MomentStep);
        for (int i = 0; i < snapshot.moments.Count; i++)
            Moment(new Rect(0f, i * MomentStep, view.width, MomentStep - 2f), snapshot.moments[i], i % 2 == 1);
        S.EndScroll();
    }

    private void EraBand(Rect rect)
    {
        List<EraSpan> eras = snapshot.eras;
        int total = 0;
        for (int i = 0; i < eras.Count; i++)
            total += eras[i].Ticks;
        float x = rect.x;
        for (int i = 0; i < eras.Count; i++)
        {
            float share = total > 0 ? eras[i].Ticks / (float)total : 1f / eras.Count;
            float width = i == eras.Count - 1 ? rect.xMax - x : Mathf.Max(2f, Mathf.Round(rect.width * share));
            Rect segment = new(x, rect.y, width, rect.height);
            Color color = S.TechColor(eras[i].level);
            S.Fill(segment.ContractedBy(1f), color);
            if (width > 60f)
                S.LabelTruncated(segment.ContractedBy(6f, 0f), eras[i].label, TextAnchor.MiddleCenter, S.TextOn(color));
            S.Tip(segment, eras[i].label, snapshot.eraDays[i]);
            x += width;
        }
    }

    private static void Moment(Rect rect, StoryMoment moment, bool odd)
    {
        HistoryEntry entry = moment.entry;
        EntryText text = EntryText.Of(entry);
        Color accent = HistoryLooks.Color(entry.category);
        float hover = S.ListRow(rect, false, odd, accent);
        float x = rect.x + 8f;
        S.LabelTruncated(new Rect(x, rect.y, 140f, rect.height), moment.caption, TextAnchor.MiddleLeft, S.TextYellow);
        x += 148f;
        S.LabelTruncated(new Rect(x, rect.y, 150f, rect.height), text.date, TextAnchor.MiddleLeft, S.TextDim);
        x += 158f;
        S.DrawIcon(new Rect(x, rect.y + (rect.height - 18f) / 2f, 18f, 18f), HistoryLooks.Icon(entry.category), text.tint ?? accent);
        x += 26f;
        S.LabelTruncated(new Rect(x, rect.y, rect.xMax - x - 6f, rect.height), text.text, TextAnchor.MiddleLeft, Color.Lerp(S.TextBright, Color.white, hover));
        S.Tip(rect, text.text, text.tipBody);
        if (Widgets.ButtonInvisible(rect))
        {
            HistoryEntry clicked = entry;
            S.Later(() => EntryActions.Open(clicked, inPlay: false));
        }
    }

    private void Colonists(Rect rect)
    {
        Rect body = S.Panel(rect, pageLabels[1], HistoryLooks.ColonistsTex);
        List<EndingColonist> colonists = snapshot.colonists;
        if (colonists.Count == 0)
        {
            S.Empty(body, noColonists);
            return;
        }
        int perRow = Mathf.Max(1, Mathf.FloorToInt((body.width - Skin.ScrollBarRoom + 8f) / (CardWidth + 8f)));
        int rows = Mathf.CeilToInt(colonists.Count / (float)perRow);
        Rect view = S.BeginScroll(body, ref colonistScroll, rows * (CardHeight + 8f));
        for (int i = 0; i < colonists.Count; i++)
        {
            Rect card = new((i % perRow) * (CardWidth + 8f), (i / perRow) * (CardHeight + 8f), CardWidth, CardHeight);
            if (card.yMax >= colonistScroll.y && card.y <= colonistScroll.y + body.height)
                Card(card, colonists[i]);
        }
        S.EndScroll();
    }

    private void Card(Rect rect, EndingColonist colonist)
    {
        Color honor = colonist.Featured ? colonist.HonorColor : S.Gray;
        float hover = S.Card(rect, honor);
        Rect slot = new(rect.x + (rect.width - PortraitSize) / 2f, rect.y + 8f, PortraitSize, PortraitSize);
        try
        {
            S.Portrait(slot, colonist.pawn, colonist.dead ? S.RedAccent : honor);
        }
        catch (Exception)
        {
            // A wiped pawn's portrait can fail to render; the card still shows their name
        }
        float y = slot.yMax + 4f;
        S.LabelTruncated(new Rect(rect.x + 4f, y, rect.width - 8f, 22f), colonist.name, TextAnchor.MiddleCenter, Color.Lerp(S.TextBright, Color.white, hover));
        y += 22f;
        S.LabelTruncated(new Rect(rect.x + 4f, y, rect.width - 8f, 20f), colonist.status, TextAnchor.MiddleCenter, colonist.dead ? S.TextRed : S.TextDim);
        y += 20f;
        if (colonist.Featured)
            S.LabelTruncated(new Rect(rect.x + 4f, y, rect.width - 8f, 20f), colonist.HonorLabel, TextAnchor.MiddleCenter, colonist.HonorColor);
        S.Tip(rect, colonist.name, colonist.status);
        if (Widgets.ButtonInvisible(rect))
        {
            EndingColonist clicked = colonist;
            S.Later(() => Find.WindowStack.Add(new Dialog_ColonistStory(ColonistStory.Build(clicked, snapshot.colonists, snapshot.eras))));
        }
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
            bool enabled = button.enabled && FadeFinished;
            if (S.Button(rect, button.label, button.icon, button.raised ? S.Green : S.Gray, enabled, button.tip, button.label, false, button.raised))
            {
                Action? action = button.action;
                S.Later(() =>
                {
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
        if (snapshot.victory)
        {
            buttons.Add(new EndingButton
            {
                label = "ColonyHistory_Button_Credits".Translate(),
                icon = HistoryLooks.CreditsTex,
                raised = true,
                enabled = credits != null,
                action = credits == null ? null : () => EndingController.PlayCredits(credits),
            });
            if (credits == null || !credits.exitToMainMenu)
                buttons.Add(new EndingButton { label = "ColonyHistory_Button_KeepPlaying".Translate(), icon = HistoryLooks.PlayTex });
            else
                buttons.Add(new EndingButton { label = "GameOverMainMenu".Translate(), icon = HistoryLooks.MainMenuTex, action = GenScene.GoToMainMenu });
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
