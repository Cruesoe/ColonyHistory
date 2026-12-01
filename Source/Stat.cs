using UnityEngine;

namespace ColonyHistory;

// A count on the title bar; text is the vanilla label, built with the count
public readonly struct Stat
{
    public readonly string icon;
    public readonly int count;
    public readonly Color color;
    public readonly string title;
    public readonly string tip;
    public readonly string text;

    public Stat(string icon, int count, Color color, string title, string tip)
    {
        this.icon = icon;
        this.count = count;
        this.color = color;
        this.title = title;
        this.tip = tip;
        text = title + ": " + count;
    }
}