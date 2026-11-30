using System;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace ColonyHistory.Views;

[StaticConstructorOnStartup]
public static class HistoryLooks
{
    public const string PackageId = "cruesoe.colonyhistory";

    public static readonly HistoryCategory[] Categories = (HistoryCategory[])Enum.GetValues(typeof(HistoryCategory));

    public static readonly Texture2D TitleTex = CoreWidgets.Icon("scroll");
    public static readonly Texture2D FiltersTex = CoreWidgets.Icon("funnel");
    public static readonly Texture2D ColonistsTex = CoreWidgets.Icon("users");
    public static readonly Texture2D ErasTex = CoreWidgets.Icon("hourglass-medium");
    public static readonly Texture2D StoryTex = CoreWidgets.Icon("book-open");
    public static readonly Texture2D StatsTex = CoreWidgets.Icon("chart-bar");
    public static readonly Texture2D TimelineTex = CoreWidgets.Icon("list");
    public static readonly Texture2D ScoreTex = CoreWidgets.Icon("trophy");
    public static readonly Texture2D CreditsTex = CoreWidgets.Icon("music-notes");
    public static readonly Texture2D PlayTex = CoreWidgets.Icon("play");
    public static readonly Texture2D MainMenuTex = CoreWidgets.Icon("sign-in");
    public static readonly Texture2D LostTex = CoreWidgets.Icon("flag");
    public static readonly Texture2D ReconstructedTex = CoreWidgets.Icon("clock");
    public static readonly Texture2D JumpTex = CoreWidgets.Icon("arrow-square-out");
    public static readonly Texture2D WealthTex = CoreWidgets.Icon("coins");
    public static readonly Texture2D CalendarTex = CoreWidgets.Icon("calendar");

    private static readonly Texture2D[] icons =
    {
        CoreWidgets.Icon("envelope"),
        CoreWidgets.Icon("chat-text"),
        CoreWidgets.Icon("flask"),
        CoreWidgets.Icon("hourglass"),
        CoreWidgets.Icon("skull"),
        CoreWidgets.Icon("user-plus"),
        CoreWidgets.Icon("user-minus"),
        CoreWidgets.Icon("heart"),
        CoreWidgets.Icon("house"),
        CoreWidgets.Icon("sword"),
        CoreWidgets.Icon("medal"),
        CoreWidgets.Icon("flag-banner"),
    };

    private static readonly string[] labels = new string[Categories.Length];
    private static readonly string[] tips = new string[Categories.Length];
    private static readonly string[] keys = new string[Categories.Length];

    static HistoryLooks()
    {
        for (int i = 0; i < Categories.Length; i++)
        {
            keys[i] = Categories[i].ToString();
            labels[i] = ("ColonyHistory_Category_" + keys[i]).Translate();
            tips[i] = ("ColonyHistory_Category_" + keys[i] + "Tip").Translate();
        }
    }

    public static Texture2D Icon(HistoryCategory category) => icons[(int)category];

    public static string Label(HistoryCategory category) => labels[(int)category];

    public static string Tip(HistoryCategory category) => tips[(int)category];

    public static Color Color(HistoryCategory category) => Theme.ModColor(PackageId, keys[(int)category]);
}
