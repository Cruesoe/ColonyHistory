using System;
using UnityEngine;
using Verse;

namespace ColonyHistory.Views;

[StaticConstructorOnStartup]
public static class HistoryLooks
{
    public const string PackageId = "cruesoe.colonyhistory";

    public static readonly HistoryCategory[] Categories = (HistoryCategory[])Enum.GetValues(typeof(HistoryCategory));

    public static Texture2D? TitleTex => Skin.Current.Icon("scroll");
    public static Texture2D? FiltersTex => Skin.Current.Icon("funnel");
    public static Texture2D? ColonistsTex => Skin.Current.Icon("users");
    public static Texture2D? ErasTex => Skin.Current.Icon("hourglass-medium");
    public static Texture2D? StoryTex => Skin.Current.Icon("book-open");
    public static Texture2D? StatsTex => Skin.Current.Icon("chart-bar");
    public static Texture2D? TimelineTex => Skin.Current.Icon("list");
    public static Texture2D? VictoryTex => Skin.Current.Icon("trophy");
    public static Texture2D? CreditsTex => Skin.Current.Icon("music-notes");
    public static Texture2D? PlayTex => Skin.Current.Icon("play");
    public static Texture2D? MainMenuTex => Skin.Current.Icon("sign-in");
    public static Texture2D? LostTex => Skin.Current.Icon("flag");
    public static Texture2D? ReconstructedTex => Skin.Current.Icon("clock");
    public static Texture2D? JumpTex => Skin.Current.Icon("arrow-square-out");
    public static Texture2D? WealthTex => Skin.Current.Icon("coins");
    public static Texture2D? CalendarTex => Skin.Current.Icon("calendar");

    public static readonly string[] IconNames =
    {
        "envelope",
        "chat-text",
        "flask",
        "hourglass",
        "skull",
        "user-plus",
        "user-minus",
        "heart",
        "house",
        "sword",
        "medal",
        "flag-banner",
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

    public static Texture2D? Icon(HistoryCategory category) => Skin.Current.Icon(IconNames[(int)category]);

    public static string Label(HistoryCategory category) => labels[(int)category];

    public static string Tip(HistoryCategory category) => tips[(int)category];

    public static string Key(HistoryCategory category) => keys[(int)category];

    public static Color Color(HistoryCategory category) => Skin.Current.CategoryColor(category);
}
