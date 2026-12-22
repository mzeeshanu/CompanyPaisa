using System.Net;
using System.Text.RegularExpressions;

namespace CompanyPaisa.Importer.Postings;

/// <summary>A job ad's HTML as plain text that keeps its shape: paragraphs, and "- " before list items.</summary>
public static partial class AdText
{
    public static string? From(string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return null;
        var t = html;
        // Greenhouse sends its HTML escaped, so "&lt;p&gt;" is a tag there; elsewhere it is text about HTML.
        if (!Tag().IsMatch(t) && t.Contains("&lt;", StringComparison.Ordinal)) t = WebUtility.HtmlDecode(t);
        t = Unseen().Replace(t, " ");
        t = Whitespace().Replace(t, " ");
        t = ListItem().Replace(t, "\n- ");
        t = Block().Replace(t, "\n");
        t = WebUtility.HtmlDecode(Tag().Replace(t, ""));
        var lines = t.Split('\n').Select(l => Whitespace().Replace(l, " ").Trim()).Where(l => l.Length > 0 && l != "-");
        var text = string.Join('\n', lines);
        return text.Length == 0 ? null : text;
    }

    /// <summary>"remote", "hybrid" or "onSite" from the hiring system's own field or an ad's place ("Remote - US"); null when it doesn't say.</summary>
    public static string? WorkMode(string? words) =>
        words is null ? null
        : Hybrid().IsMatch(words) ? "hybrid"
        : Remote().IsMatch(words) ? "remote"
        : OnSite().IsMatch(words) ? "onSite"
        : null;

    [GeneratedRegex(@"</?[a-zA-Z][^<>]*>")] private static partial Regex Tag();
    [GeneratedRegex(@"<!--[\s\S]*?-->|<(script|style)\b[\s\S]*?</\1>", RegexOptions.IgnoreCase)] private static partial Regex Unseen();
    [GeneratedRegex(@"[\s\u00a0\u202f\u200b]+")] private static partial Regex Whitespace();
    [GeneratedRegex(@"<li\b[^>]*>", RegexOptions.IgnoreCase)] private static partial Regex ListItem();
    [GeneratedRegex(@"</?(?:p|div|h[1-6]|ul|ol|table|tr|section|article|blockquote|header|footer)\b[^>]*>|</li>|<br\b[^>]*>|<hr\b[^>]*>", RegexOptions.IgnoreCase)] private static partial Regex Block();
    [GeneratedRegex(@"\bhybrid\b", RegexOptions.IgnoreCase)] private static partial Regex Hybrid();
    [GeneratedRegex(@"\bremote\b", RegexOptions.IgnoreCase)] private static partial Regex Remote();
    [GeneratedRegex(@"\bon-?\s?site\b|\bin[- ]office\b", RegexOptions.IgnoreCase)] private static partial Regex OnSite();
}
