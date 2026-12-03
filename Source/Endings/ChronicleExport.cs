using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using ColonyHistory.Views;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyHistory.Endings;

// The whole chronicle as one self-contained HTML page, images embedded
public static class ChronicleExport
{
    private const int PortraitPixels = 200;
    private const int IconPixels = 128;

    public static void Export(EndingSnapshot snapshot)
    {
        string path;
        try
        {
            string folder = Path.Combine(GenFilePaths.SaveDataFolderPath, "ColonyHistory");
            Directory.CreateDirectory(folder);
            path = Path.Combine(folder, GenFile.SanitizedFileName(snapshot.colonyName.StripTags() + " " + snapshot.span) + ".html");
            File.WriteAllText(path, Page(snapshot), new UTF8Encoding(false));
        }
        catch (Exception e)
        {
            Log.Error("[Colony History] Could not export the chronicle: " + e);
            Messages.Message("ColonyHistory_Export_Failed".Translate(), MessageTypeDefOf.RejectInput, false);
            return;
        }
        Messages.Message("ColonyHistory_Export_Saved".Translate(path), MessageTypeDefOf.TaskCompletion, false);
        Application.OpenURL(new Uri(path).AbsoluteUri);
    }

    private static string Page(EndingSnapshot snapshot)
    {
        StringBuilder html = new();
        string title = "ColonyHistory_Book_ChronicleOf".Translate() + " " + snapshot.colonyName;
        html.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">");
        html.Append("<title>").Append(E(title)).Append("</title><style>").Append(Style).Append("</style></head><body><main>");
        TitleSection(html, snapshot);
        ColonySection(html, snapshot);
        foreach (ChronicleYear year in snapshot.years)
            YearSection(html, year);
        RosterSection(html, snapshot);
        html.Append("<p class=\"end\">").Append(E("ColonyHistory_Book_End".Translate())).Append("</p></main></body></html>");
        return html.ToString();
    }

    private static void TitleSection(StringBuilder html, EndingSnapshot snapshot)
    {
        html.Append("<section class=\"title\"><p class=\"dim big\">").Append(E("ColonyHistory_Book_ChronicleOf".Translate())).Append("</p>");
        html.Append("<h1>").Append(E(snapshot.colonyName)).Append("</h1><hr><p class=\"dim big\">").Append(E(snapshot.span)).Append("</p>");
        html.Append("<p class=\"big ").Append(snapshot.victory ? "gold" : "").Append("\">").Append(E(snapshot.heading)).Append("</p>");
        html.Append("<p class=\"dim\">").Append(E(snapshot.lasted)).Append("</p>");
        html.Append("<p class=\"gold big\">").Append(E("ColonyHistory_Book_FinalWealth".Translate())).Append("</p><p class=\"gold huge\">").Append(E(snapshot.finalWealth)).Append("</p>");
        if (!snapshot.ideoName.NullOrEmpty())
        {
            html.Append("<p class=\"gold big\">").Append(E("ColonyHistory_Book_Ideoligion".Translate())).Append("</p>");
            string? icon = snapshot.ideoIcon != null ? Png(snapshot.ideoIcon, IconPixels, IconPixels) : null;
            if (icon != null)
                html.Append("<div class=\"ideo\" style=\"background:").Append(Hex(snapshot.ideoColor)).Append(";-webkit-mask-image:url(").Append(icon).Append(");mask-image:url(").Append(icon).Append(")\"></div>");
            html.Append("<p class=\"big\">").Append(E(snapshot.ideoName)).Append("</p><p class=\"dim\">").Append(E(snapshot.ideoMemes)).Append("</p>");
        }
        html.Append("</section>");
    }

    private static void ColonySection(StringBuilder html, EndingSnapshot snapshot)
    {
        html.Append("<section><h2>").Append(E("ColonyHistory_Book_ColonyPage".Translate())).Append("</h2><hr><table>");
        foreach (EndingStat stat in snapshot.stats)
            html.Append("<tr title=\"").Append(E(stat.tip)).Append("\"><td class=\"dim\">").Append(E(stat.label)).Append("</td><td>").Append(E(stat.value)).Append("</td></tr>");
        html.Append("</table>");
        if (snapshot.eras.Count > 0)
        {
            html.Append("<h3>").Append(E("ColonyHistory_Eras".Translate())).Append("</h3><table>");
            for (int i = 0; i < snapshot.eras.Count; i++)
            {
                html.Append("<tr><td class=\"dim\"><span class=\"era\" style=\"background:").Append(Hex(Skin.Current.TechColor(snapshot.eras[i].level))).Append("\"></span>");
                html.Append(E(snapshot.eras[i].label)).Append("</td><td>").Append(E(snapshot.eraDays[i])).Append("</td></tr>");
            }
            html.Append("</table>");
        }
        html.Append("</section>");
    }

    private static void YearSection(StringBuilder html, ChronicleYear year)
    {
        html.Append("<section><h2 class=\"year\">").Append(E(year.label)).Append("</h2>");
        if (!year.eras.NullOrEmpty())
            html.Append("<p class=\"gold big\">").Append(E(year.eras)).Append("</p>");
        if (!year.summary.NullOrEmpty())
            html.Append("<p class=\"dim\">").Append(E(year.summary)).Append("</p>");
        html.Append("<hr>");
        if (year.candidates.Count == 0)
        {
            html.Append("<p class=\"dim\">").Append(E("ColonyHistory_Book_Quiet".Translate())).Append("</p></section>");
            return;
        }
        List<HistoryEntry> entries = new(year.candidates);
        entries.Sort((a, b) => a.tick.CompareTo(b.tick));
        Quadrum? current = null;
        foreach (HistoryEntry entry in entries)
        {
            Quadrum quadrum = HistoryDates.Quadrum(entry.tick);
            if (current != quadrum)
            {
                if (current != null)
                    html.Append("</ul>");
                current = quadrum;
                html.Append("<h4>").Append(E(quadrum.Label().CapitalizeFirst())).Append("</h4><ul>");
            }
            EntryText text = EntryText.Of(entry);
            string ink = entry.category switch
            {
                HistoryCategory.Death => " class=\"red\"",
                HistoryCategory.Ending or HistoryCategory.Era => " class=\"gold\"",
                _ => "",
            };
            html.Append("<li title=\"").Append(E(text.tipBody)).Append("\"><span class=\"mark\" style=\"background:").Append(Hex(BookInk.OnPaper(HistoryLooks.Color(entry.category)))).Append("\"></span>");
            html.Append("<span class=\"day\">").Append(E(text.day)).Append("</span><span").Append(ink).Append(">").Append(E(text.text)).Append("</span></li>");
        }
        html.Append("</ul></section>");
    }

    private static void RosterSection(StringBuilder html, EndingSnapshot snapshot)
    {
        if (snapshot.colonists.Count == 0)
            return;
        string died = "ColonyHistory_Status_Died".Translate();
        html.Append("<section><h2>").Append(E("ColonyHistory_Book_RosterPage".Translate())).Append("</h2><hr><div class=\"roster\">");
        foreach (EndingColonist colonist in snapshot.colonists)
        {
            html.Append("<div class=\"card").Append(colonist.dead ? " dead" : "").Append("\">");
            string? portrait = Portrait(colonist.pawn);
            if (portrait != null)
                html.Append("<img src=\"").Append(portrait).Append("\" alt=\"\">");
            else
                html.Append("<div class=\"noportrait\"></div>");
            html.Append("<div class=\"name\">").Append(E(colonist.name)).Append("</div>");
            if (colonist.dead && !colonist.deathCause.NullOrEmpty())
                html.Append("<div class=\"red\">").Append(E(died)).Append("</div><div class=\"red small\">").Append(E(colonist.deathCause)).Append("</div>");
            else
                html.Append("<div class=\"").Append(colonist.dead ? "red" : "dim").Append(" small\">").Append(E(colonist.status)).Append("</div>");
            if (colonist.Featured)
                html.Append("<div class=\"small\" style=\"color:").Append(Hex(BookInk.OnPaper(colonist.HonorColor))).Append("\">").Append(E(colonist.HonorLabel)).Append("</div>");
            html.Append("</div>");
        }
        html.Append("</div></section>");
    }

    private static string? Portrait(Pawn pawn)
    {
        try
        {
            RenderTexture texture = PortraitsCache.Get(pawn, new Vector2(PortraitPixels, PortraitPixels), Rot4.South, compensateForUIScale: false);
            return Png(texture, texture.width, texture.height);
        }
        catch (Exception)
        {
            // A wiped pawn's portrait can fail to render; the card still shows their name
            return null;
        }
    }

    // A data URI for any texture, read back through a render texture since game textures aren't readable
    private static string? Png(Texture source, int width, int height)
    {
        RenderTexture previous = RenderTexture.active;
        RenderTexture target = RenderTexture.GetTemporary(width, height, 0);
        Texture2D copy = new(width, height, TextureFormat.RGBA32, false);
        try
        {
            Graphics.Blit(source, target);
            RenderTexture.active = target;
            copy.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            copy.Apply();
            return "data:image/png;base64," + Convert.ToBase64String(copy.EncodeToPNG());
        }
        catch (Exception)
        {
            return null;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.Destroy(copy);
        }
    }

    private static string E(string text) => WebUtility.HtmlEncode(text.StripTags());

    private static string Hex(Color color) =>
        "#" + ((int)(Mathf.Clamp01(color.r) * 255f)).ToString("x2") + ((int)(Mathf.Clamp01(color.g) * 255f)).ToString("x2") + ((int)(Mathf.Clamp01(color.b) * 255f)).ToString("x2");

    private const string Style =
        "body{margin:0;background:#3f2414;color:#33210f;font-family:Georgia,'Times New Roman',serif;line-height:1.45}" +
        "main{max-width:820px;margin:24px auto;background:#e6d9bd;padding:40px 56px;box-shadow:0 0 0 6px #211208}" +
        "@media(max-width:700px){main{margin:0;padding:24px 16px}}" +
        "section{margin:0 0 56px;text-align:center}" +
        "h1{font-size:2.6em;margin:.2em 0}h2{font-size:2em;margin:.2em 0}h2.year{font-size:2.4em}h3{font-size:1.4em;margin:1.6em 0 .4em}" +
        "h4{text-align:left;font-weight:normal;font-size:1.2em;color:#735a3d;border-bottom:1px solid #735a3d59;margin:1em 0 .2em}" +
        "hr{border:0;border-top:1px solid #735a3d;width:50%;margin:16px auto}" +
        "p{margin:.3em 0}.big{font-size:1.3em}.huge{font-size:2.2em}.small{font-size:.9em}" +
        ".dim{color:#735a3d}.gold{color:#8c610f}.red{color:#8c1f14}" +
        "table{margin:0 auto;border-collapse:collapse;min-width:min(380px,100%)}td{padding:3px 0}td:last-child{text-align:right;padding-left:24px}td:first-child{text-align:left}" +
        ".era{display:inline-block;width:6px;height:14px;margin-right:8px;vertical-align:middle}" +
        "ul{list-style:none;padding:0;margin:0;text-align:left}li{display:flex;align-items:baseline;gap:8px;padding:2px 0}" +
        ".mark{flex:none;width:6px;height:6px;align-self:center}.day{flex:none;width:46px;color:#735a3d}" +
        ".ideo{width:64px;height:64px;margin:8px auto;-webkit-mask-size:contain;mask-size:contain}" +
        ".roster{display:flex;flex-wrap:wrap;justify-content:center;gap:10px}" +
        ".card{width:118px;padding:6px 2px}.card img,.noportrait{width:100px;height:100px;border:1px solid #735a3d;background:#00000040;display:block;margin:0 auto 4px}" +
        ".card.dead img{filter:grayscale(1);border-color:#8c1f14}.name{font-weight:bold}" +
        ".end{text-align:center;font-size:1.8em;color:#735a3d}";
}
