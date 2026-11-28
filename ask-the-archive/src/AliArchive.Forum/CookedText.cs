using System.Net;
using System.Text.RegularExpressions;

namespace AliArchive.Ask.Forum;

/// <summary>Turns Discourse "cooked" HTML into plain paragraphs.</summary>
public static partial class CookedText
{
    public static IReadOnlyList<string> Paragraphs(string? cooked)
    {
        if (string.IsNullOrWhiteSpace(cooked))
            return [];
        var html = cooked;
        html = ScriptOrStyle().Replace(html, " ");
        html = QuoteAside().Replace(html, " ");       // quotes of OTHER posts are not this post's words
        html = LightboxMeta().Replace(html, " ");     // image file names and sizes
        html = Images().Replace(html, " ");
        html = BlockEnd().Replace(html, "\n\n");
        html = Br().Replace(html, "\n");
        html = Tags().Replace(html, " ");
        html = WebUtility.HtmlDecode(html);
        var result = new List<string>();
        foreach (var block in html.Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
        {
            var text = Spaces().Replace(block, " ").Trim();
            if (text.Length >= 3)
                result.Add(text);
        }
        return result;
    }

    [GeneratedRegex(@"<(script|style)\b.*?</\1>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex ScriptOrStyle();

    [GeneratedRegex(@"<aside\b[^>]*class=""[^""]*quote[^""]*""[^>]*>.*?</aside>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex QuoteAside();

    [GeneratedRegex(@"<div\s+class=""meta"">.*?</div>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex LightboxMeta();

    [GeneratedRegex(@"<img\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex Images();

    [GeneratedRegex(@"</(p|li|h[1-6]|tr|blockquote|div|ul|ol|table|pre)>", RegexOptions.IgnoreCase)]
    private static partial Regex BlockEnd();

    [GeneratedRegex(@"<br\s*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex Br();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex Tags();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
