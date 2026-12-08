using AliArchive.Ask.Forum;
using AliArchive.Ask.Rag;

namespace AliArchive.Ask.Api;

public sealed record AskRequest(string? Question);

public sealed record ForumCitation(string Title, string Url, string Username, string Quote);

/// <summary>
/// The public answer shape. Round 9 (link design, the owner's decision): the message is in the archive's own fixed
/// words; each post used is a link with a generic label, the generic title (an official title only for official pages)
/// and "a member" in place of any name. <see cref="Citations"/> is always empty (kept so old clients still parse).
/// </summary>
public sealed record ForumAnswer(string Outcome, string Message, IReadOnlyList<ForumCitation> Citations, string Note)
{
    /// <summary>The posts the answer used: a link, the allowed title, the member name and a label. Never an excerpt.</summary>
    public IReadOnlyList<ForumLink> Links { get; init; } = [];
}

/// <summary>"A post mentioning Foreman and Kinshasa": no quote, only the topic link.</summary>
public sealed record ForumLink(string Title, string Url, string Username, string Language, string Label);

public static class ForumAnswerText
{
    public const string NotFound = "I couldn't find that in the archive.";
    public const string Refused = "I can't help with that one. I only link public posts from the archive.";
    public const string Unavailable = "I couldn't check that against the archive just now, so I'm not answering.";
    public const string Note = "Ask the Archive doesn't quote posts. It lists public posts that match your question, in its own fixed wording; members' posts can be wrong, so follow the link and check the sources in the topic.";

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
        var links = Links(r, corpus);
        if (links.Count == 0 && cites.Count == 0)
            return new ForumAnswer(Outcomes.FailClosed, Unavailable, [], Note);
        if (cites.Count > 0) // nothing is quoted since round 9; a quote here is a bug, so fail closed
            return new ForumAnswer(Outcomes.FailClosed, Unavailable, [], Note);
        return new ForumAnswer(Outcomes.Answered, ForumView.Message(r), [], Note) { Links = links };
    }

    private static List<ForumLink> Links(AskResponse r, ArchiveCorpus corpus) =>
        ForumView.Links(r, corpus).Select(l => new ForumLink(l.Title, l.Url, l.Username, l.Language, l.Label)).ToList();
}
