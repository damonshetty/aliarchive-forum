using AliArchive.Ask.Rag;

namespace AliArchive.Ask.Api;

public sealed record AskRequest(string? Question);

public sealed record ForumCitation(string Title, string Url, string Username, string Quote);

/// <summary>
/// The public answer shape. Wording is fixed: answers are presented as what
/// members' posts say, never as fact, and every quote carries its topic link.
/// </summary>
public sealed record ForumAnswer(string Outcome, string Message, IReadOnlyList<ForumCitation> Citations, string Note)
{
    /// <summary>Posts in a language the archive can't check: a link and a label, never an excerpt.</summary>
    public IReadOnlyList<ForumLink> Links { get; init; } = [];
}

/// <summary>"A post in Welsh by member, not checked": no quote, only the topic link.</summary>
public sealed record ForumLink(string Title, string Url, string Username, string Language, string Label);

public static class ForumAnswerText
{
    public const string Intro = "From members' posts in the archive (quoted as written, not checked as fact):";
    public const string NotFound = "I couldn't find that in the archive.";
    public const string Refused = "I can't help with that one. I only quote public posts from the archive.";
    public const string Unavailable = "I couldn't check that against the archive just now, so I'm not answering.";
    public const string Note = "Ask the Archive only quotes public forum posts. It doesn't write its own answers, and members' posts can be wrong, so follow the link and check the sources in the topic.";

    public static ForumAnswer From(AskResponse r, ArchiveCorpus corpus)
    {
        if (r.Outcome != Outcomes.Answered)
        {
            var message = r.Outcome switch
            {
                Outcomes.RefusedSafety => Refused,
                Outcomes.RefusedWeakEvidence => NotFound,
                _ => Unavailable
            };
            return new ForumAnswer(r.Outcome, message, [], Note) { Links = Links(r, corpus) };
        }
        var cites = new List<ForumCitation>();
        foreach (var c in r.Citations)
        {
            if (!corpus.Prepared.TryGetValue(c.DocumentId, out var doc) || doc.Document.Url is null)
                return new ForumAnswer(Outcomes.FailClosed, Unavailable, [], Note);
            cites.Add(new ForumCitation(doc.Document.Title, doc.Document.Url, doc.Document.Author ?? "", c.Quote));
        }
        return new ForumAnswer(Outcomes.Answered, Intro, cites, Note) { Links = Links(r, corpus) };
    }

    public static string LinkLabel(string language, string username) =>
        $"A post in {language} by {(username.Length > 0 ? username : "a member")}, not checked";

    private static List<ForumLink> Links(AskResponse r, ArchiveCorpus corpus)
    {
        if (r.Outcome == Outcomes.RefusedSafety) return [];
        var links = new List<ForumLink>();
        foreach (var l in r.Links)
        {
            if (!corpus.Prepared.TryGetValue(l.DocumentId, out var doc) || doc.Document.Url is null) continue;
            var user = doc.Document.Author ?? "";
            links.Add(new ForumLink(doc.Document.Title, doc.Document.Url, user, l.Language, LinkLabel(l.Language, user)));
        }
        return links;
    }
}
