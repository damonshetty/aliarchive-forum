using AliArchive.Ask.Rag;

namespace AliArchive.Ask.Forum;

/// <summary>
/// What a visitor sees for an answer: each citation's topic title, member name and quote, and each link's title and
/// label. The API (ForumAnswerText) and the reviewer-set gate (ReviewerSets) both use this, so the gate scores exactly
/// the strings the API returns.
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
            cites.Add(new Cite(DisplayTitle(doc.Document.Title), doc.Document.Url, DisplayUser(doc.Document.Author ?? ""), c.Quote));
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
            var user = DisplayUser(doc.Document.Author ?? "");
            links.Add(new Link(DisplayTitle(doc.Document.Title), doc.Document.Url, user, l.Language, LinkLabel(l.Language, user)));
        }
        return links;
    }

    public const string HiddenTitle = "A topic in the archive";
    public const string HiddenUser = "a member";

    /// <summary>A topic title is shown only when it passes the same positive check as a quote (<see cref="QuoteGate.TitleOk"/>).</summary>
    public static string DisplayTitle(string title) => QuoteGate.TitleOk(title) ? title : HiddenTitle;

    /// <summary>A member name is shown only when it passes <see cref="QuoteGate.NameOk"/>; otherwise "a member".</summary>
    public static string DisplayUser(string username) => QuoteGate.NameOk(username) ? username : HiddenUser;

    /// <summary>
    /// Generic link label (round 6): no member name and no member text, only a language name from the fixed list
    /// ("an unknown language" when unsure). <paramref name="username"/> is ignored; it is kept for callers.
    /// </summary>
    public static string LinkLabel(string language, string username = "") =>
        string.IsNullOrWhiteSpace(language) ? "A post in this topic, not quoted" : $"A post in {language} in this topic, not quoted";

    /// <summary>Every string a visitor would see, joined (for leak checks).</summary>
    public static string Visible(IEnumerable<Cite> cites, IEnumerable<Link> links) =>
        string.Join(" || ", cites.SelectMany(c => new[] { c.Quote, c.Title, c.Username })
            .Concat(links.SelectMany(l => new[] { l.Label, l.Title })));
}
