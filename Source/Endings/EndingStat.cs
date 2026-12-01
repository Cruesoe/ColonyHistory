using System.Collections.Generic;
using UnityEngine;

namespace ColonyHistory.Endings;

public class EndingStat
{
    public Texture2D? icon;
    public string label = "";
    public string value = "";
    public string tip = "";
    // What a click lists, when there is anything to list
    public string listTitle = "";
    public List<HistoryEntry>? entries;
    public List<StatPerson>? people;

    public bool HasList => entries != null || people != null;
}
