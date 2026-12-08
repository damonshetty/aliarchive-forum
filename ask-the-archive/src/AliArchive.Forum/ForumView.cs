using AliArchive.Ask.Rag;

namespace AliArchive.Ask.Forum;

/// <summary>
/// What a visitor sees for an answer: the message and, for each post used, a link with a generic label and the generic
/// title (an official title only for official pages). Round 9: nothing is quoted and no member name is shown. The API (ForumAnswerText) and the
/// reviewer-set gate (ReviewerSets) both use this, so the gate scores exactly the strings the API returns.
/// </summary>
public static class ForumView
{
    public sealed record Cite(string Title, string Url, string Username, string Quote);

    public sealed record Link(string Title, string Url, string Username, string Language, string Label);

    /// <summary>Citations for an answered response; null when a cited document has no public link (fail closed).</summary>
    public static List<Cite>? Citations(AskResponse r, ArchiveCorpus corpus)
    {
        var cites = new List<Cite>();
        foreach (var c in r.Citations)
        {
            if (!corpus.Prepared.TryGetValue(c.DocumentId, out var doc) || doc.Document.Url is null)
                return null;
            cites.Add(new Cite(CiteTitle(doc), SlugFree(doc.Document.Url), DisplayUser(doc.Document.Author ?? ""), c.Quote));
        }
        return cites;
    }

    public static List<Link> Links(AskResponse r, ArchiveCorpus corpus)
    {
        if (r.Outcome == Outcomes.RefusedSafety) return [];
        var links = new List<Link>();
        foreach (var l in r.Links)
        {
            if (!corpus.Prepared.TryGetValue(l.DocumentId, out var doc) || doc.Document.Url is null) continue;
            links.Add(new Link(CiteTitle(doc), SlugFree(doc.Document.Url), HiddenUser, "", Label(doc)));
        }
        return links;
    }

    /// <summary>The answer in the archive's own words (fixed sentences plus the visitor's words each post contains).</summary>
    public static string Message(AskResponse r) =>
        r.Links.Count == 0 ? "" : AnswerText.Found(r.Links, "post") + " " + NotQuoted;

    public const string NotQuoted = "Members' posts are not quoted; follow the links to read them.";

    /// <summary>Generic link label (round 9, the owner's 15:40 decision): no member name, no title, no post text.</summary>
    public static string Label(PreparedDocument doc) => doc.OfficialTitleShown ? OfficialLabel : PostLabel;

    public const string PostLabel = "A post in the archive";
    public const string OfficialLabel = "An official page of the archive";


    /// <summary>
    /// Defence in depth: every link shown is exactly {origin}/t/{id}/{post_number}, never a slug (Discourse builds it
    /// from the topic title), query or fragment.
    /// "/t/some-title/7066/1" becomes "/t/7066/1"; "/t/some-title/7066" and "/t/7066" (a topic with no post number)
    /// become "/t/7066/1", its first post. Anything else (another path, a relative or non-http link, a bad URL) is
    /// dropped: the result is "" and the link is shown as its label with no address.
    /// </summary>
    public static string SlugFree(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || (u.Scheme != Uri.UriSchemeHttps && u.Scheme != Uri.UriSchemeHttp))
            return "";
        var origin = u.GetLeftPart(UriPartial.Authority);
        var path = u.AbsolutePath;
        var m = PostPath.Match(path);
        if (m.Success) return $"{origin}/t/{m.Groups["id"].Value}/{m.Groups["n"].Value}";
        m = TopicPath.Match(path);
        return m.Success ? $"{origin}/t/{m.Groups["id"].Value}/1" : "";
    }

    // /t/{id}/{n} or /t/{slug}/{id}/{n}, optional trailing slash.
    private static readonly System.Text.RegularExpressions.Regex PostPath = new(@"^/t/(?:[^/]+/)?(?<id>\d+)/(?<n>\d+)/?$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    // /t/{id} or /t/{slug}/{id} where the slug is not all digits (so "/t/12/34" is always read as topic 12, post 34).
    private static readonly System.Text.RegularExpressions.Regex TopicPath = new(@"^/t/(?:[^/]*[^/0-9][^/]*/)?(?<id>\d+)/?$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    public const string HiddenTitle = CorpusDocument.GenericTitle;
    public const string HiddenUser = "a member";

    /// <summary>
    /// Member topic titles are never shown; every member topic is "A topic in the archive". Only a staff post in an
    /// official policy topic (15/16/18) keeps the official title, and only when the title passes
    /// <see cref="QuoteGate.OfficialTitleOk"/> and the post is not held (<see cref="CorpusDocument.Official"/>).
    /// </summary>
    public static string DisplayTitle(string title, bool official = false) => official && QuoteGate.OfficialTitleOk(title) ? title : HiddenTitle;

    /// <summary>The title shown for a post: the official title only for an un-held staff post in a policy topic (the official source path).</summary>
    public static string CiteTitle(PreparedDocument doc) =>
        DisplayTitle(doc.Document.Title, doc.OfficialTitleShown);

    /// <summary>A member name is shown only when it passes <see cref="QuoteGate.NameOk"/>; otherwise "a member".</summary>
    public static string DisplayUser(string username) => QuoteGate.NameOk(username) ? username : HiddenUser;

    /// <summary>Every string a visitor would see, joined (for leak checks).</summary>
    public static string Visible(IEnumerable<Cite> cites, IEnumerable<Link> links, string message = "") =>
        string.Join(" || ", new[] { message }.Concat(cites.SelectMany(c => new[] { c.Quote, c.Title, c.Username }))
            .Concat(links.SelectMany(l => new[] { l.Label, l.Title, l.Username })));
}
