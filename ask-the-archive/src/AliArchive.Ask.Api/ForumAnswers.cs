using AliArchive.Ask.Forum;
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
        var cites = ForumView.Citations(r, corpus);
        if (cites is null)
            return new ForumAnswer(Outcomes.FailClosed, Unavailable, [], Note);
        return new ForumAnswer(Outcomes.Answered, Intro, cites.Select(c => new ForumCitation(c.Title, c.Url, c.Username, c.Quote)).ToList(), Note) { Links = Links(r, corpus) };
    }

    public static string LinkLabel(string language, string username) => ForumView.LinkLabel(language, username);

    private static List<ForumLink> Links(AskResponse r, ArchiveCorpus corpus) =>
        ForumView.Links(r, corpus).Select(l => new ForumLink(l.Title, l.Url, l.Username, l.Language, l.Label)).ToList();
}
