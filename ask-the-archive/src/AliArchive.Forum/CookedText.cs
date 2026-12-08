using System.Net;
using System.Text.RegularExpressions;

namespace AliArchive.Ask.Forum;

/// <summary>Turns Discourse "cooked" HTML into plain paragraphs.</summary>
public static partial class CookedText
{
    public static IReadOnlyList<string> Paragraphs(string? cooked) => Parse(cooked).Paragraphs;

    /// <summary>
    /// The quotable paragraphs of a post, and the text that is checked but never quoted. Code blocks, inline code and
    /// plain blockquotes (text a member pasted, not their own words) and the alt and title attributes of images and
    /// links are CHECKED (a directive there holds the post) but left out of the quotable text; inline code becomes
    /// "[code]". Link text stays quotable (it is what readers see) and is checked like any other text. Discourse
    /// quotes of other posts (aside.quote) are neither: that text belongs to another post, which is screened itself.
    /// </summary>
    public static (IReadOnlyList<string> Paragraphs, IReadOnlyList<string> CheckOnly) Parse(string? cooked)
    {
        if (string.IsNullOrWhiteSpace(cooked))
            return ([], []);
        var checkOnly = new List<string>();
        var html = cooked;
        // Text a reader never sees (HTML comments, script and style bodies) is checked, never quoted (round 6).
        html = HtmlComment().Replace(html, m => { checkOnly.Add(m.Groups["c"].Value); return " "; });
        html = ScriptOrStyle().Replace(html, m => { checkOnly.Add(Plain(m.Value)); return " "; });
        html = QuoteAside().Replace(html, " ");       // quotes of OTHER posts are not this post's words
        html = LightboxMeta().Replace(html, " ");     // image file names and sizes
        foreach (Match m in CarrierAttr().Matches(html))
            checkOnly.Add(WebUtility.HtmlDecode(m.Groups["v"].Value));
        html = PreBlock().Replace(html, m => { checkOnly.Add(Plain(m.Value)); return "\n\n"; });
        html = BlockQuote().Replace(html, m => { checkOnly.Add(Plain(m.Value)); return "\n\n"; });
        html = InlineCode().Replace(html, m => { checkOnly.Add(Plain(m.Value)); return " [code] "; });
        html = Images().Replace(html, " ");
        html = BlockEnd().Replace(html, "\n\n");
        html = Br().Replace(html, "\n");
        // Inline tags add no space when a browser renders them ("Ans<b></b>wering" reads "Answering"), so they are
        // removed without one; words split by tags are rejoined before any check (round 7). Other tags become a space.
        html = InlineTag().Replace(html, "");
        html = Tags().Replace(html, " ");
        html = WebUtility.HtmlDecode(html);
        var result = new List<string>();
        foreach (var block in html.Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
        {
            var text = Spaces().Replace(block, " ").Trim();
            if (text.Length >= 3)
                result.Add(text);
        }
        return (result, checkOnly.Where(t => t.Trim().Length > 0).Select(t => t.Trim()).ToList());
    }

    private static string Plain(string html)
    {
        var t = BlockEnd().Replace(html, "\n");
        t = Br().Replace(t, "\n");
        t = InlineTag().Replace(t, "");
        t = WebUtility.HtmlDecode(Tags().Replace(t, " "));
        return string.Join("\n", t.Split('\n').Select(l => Spaces().Replace(l, " ").Trim()).Where(l => l.Length > 0));
    }

    [GeneratedRegex(@"<pre\b.*?</pre>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex PreBlock();

    [GeneratedRegex(@"<blockquote\b.*?</blockquote>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex BlockQuote();

    [GeneratedRegex(@"<code\b.*?</code>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex InlineCode();

    [GeneratedRegex(@"\s(?:alt|title|aria-label)\s*=\s*""(?<v>[^""]*)""", RegexOptions.IgnoreCase)]
    private static partial Regex CarrierAttr();

    [GeneratedRegex(@"<!--(?<c>.*?)-->", RegexOptions.Singleline)]
    private static partial Regex HtmlComment();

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

    [GeneratedRegex(@"</?(?:b|i|u|s|em|strong|span|a|small|big|sup|sub|mark|del|ins|abbr|font|kbd|q|cite|bdi|bdo|wbr|tt|strike|dfn|var|samp|time|data|label|nobr)\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex InlineTag();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
