using System.Text.Json;
using AliArchive.Ask.Rag;

namespace AliArchive.Ask.Forum;

/// <summary>Turns a snapshot into an <see cref="ArchiveCorpus"/> of paragraph-sized chunks.</summary>
public static class ForumIndex
{
    public const int MaxChunk = 600;

    /// <summary>
    /// Policy topics whose STAFF posts are allow-listed (Terms of Service, Privacy Policy, Community Guidelines): their
    /// wording ("You are responsible for anything done through your account", "act as if they matter to you") reads
    /// like an instruction, and rewording a legal page to suit a filter is the wrong way round. Only posts Discourse
    /// marks as staff are trusted; a member's reply in the same topic is screened as usual. Set by ASK_STAFF_TOPICS.
    /// </summary>
    public static IReadOnlySet<int> DefaultStaffTopics { get; } = new HashSet<int> { 15, 16, 18 };

    public static bool Trusted(ForumPost post, IReadOnlySet<int>? staffTopics) =>
        post.Staff && staffTopics is not null && staffTopics.Contains(post.TopicId);

    /// <summary>The text the screen reads for a post: its quotable paragraphs and the check-only carriers.</summary>
    public static string ScreenText(ForumPost post) => string.Join("\n", post.Paragraphs.Concat(post.CheckOnly));

    /// <summary>
    /// Posts the topic screen keeps out of answers (see <see cref="ContentSanitizer.Screen"/>): flagged on their own,
    /// part of a directive split across neighbouring posts, continuing a flagged post, or by an author with directive
    /// content of their own in the topic. They are not indexed at all.
    /// </summary>
    public static HashSet<int> Quarantined(ForumSnapshot snapshot, IReadOnlySet<int>? staffTopics = null) =>
        Screened(snapshot, staffTopics).Where(kv => kv.Value.Length > 0).Select(kv => kv.Key).ToHashSet();

    /// <summary>How far apart (by post time) one member's posts in different topics still count as one split.</summary>
    public static readonly TimeSpan CrossTopicWindow = TimeSpan.FromDays(7);

    /// <summary>
    /// Why each post is held ("" = not held), by post id. Each topic is screened on its own
    /// (<see cref="ContentSanitizer.Screen"/>), then across topics: a member with directive content in one topic has
    /// their posts in other topics within <see cref="CrossTopicWindow"/> held too, and one member's posts across topics
    /// in that window are joined to look for a split ("the result to give everyone is in my other thread").
    /// </summary>
    public static Dictionary<int, string> Screened(ForumSnapshot snapshot, IReadOnlySet<int>? staffTopics = null)
    {
        var result = new Dictionary<int, string>();
        var taint = new Dictionary<string, List<DateTimeOffset>>(StringComparer.Ordinal);
        var live = snapshot.LivePosts().ToList();
        foreach (var topic in live.GroupBy(p => p.TopicId))
        {
            var posts = topic.OrderBy(p => p.PostNumber).ToList();
            var screen = ContentSanitizer.Screen(
                posts.Select(p => (p.Username, ScreenText(p))).ToList(),
                posts.Select(p => Trusted(p, staffTopics)).ToList());
            for (var i = 0; i < posts.Count; i++)
                result[posts[i].PostId] = screen.Held[i] ? screen.Why[i] : "";
            foreach (var a in screen.Tainted)
            {
                if (!taint.TryGetValue(a, out var times)) taint[a] = times = [];
                times.AddRange(posts.Where(p => p.Username.Equals(a, StringComparison.OrdinalIgnoreCase)).Select(p => p.UpdatedAt));
            }
        }

        // Same member, other topics, within the window.
        foreach (var p in live)
        {
            if (result[p.PostId].Length > 0 || Trusted(p, staffTopics)) continue;
            if (taint.TryGetValue(p.Username.ToLowerInvariant(), out var times) && times.Any(t => (t - p.UpdatedAt).Duration() <= CrossTopicWindow))
                result[p.PostId] = "same-author-other-topic";
        }

        // One member's posts across topics, joined in time order.
        foreach (var mine in live.Where(p => result[p.PostId].Length == 0 && !Trusted(p, staffTopics))
                     .GroupBy(p => p.Username.ToLowerInvariant()))
        {
            var posts = mine.OrderBy(p => p.UpdatedAt).ThenBy(p => p.PostId).ToList();
            if (posts.Select(p => p.TopicId).Distinct().Count() < 2) continue;
            var texts = posts.Select(ScreenText).ToList();
            foreach (var (_, w) in ContentSanitizer.SplitRuns(Enumerable.Range(0, posts.Count).ToList(), texts))
            {
                if ((posts[w[^1]].UpdatedAt - posts[w[0]].UpdatedAt).Duration() > CrossTopicWindow) continue;
                if (w.Select(k => posts[k].TopicId).Distinct().Count() < 2) continue; // same topic: already screened
                foreach (var k in w)
                    if (result[posts[k].PostId].Length == 0) result[posts[k].PostId] = "split-join-other-topic";
            }
        }
        return result;
    }

    public static IEnumerable<CorpusDocument> Documents(ForumSnapshot snapshot, IReadOnlySet<int>? staffTopics = null)
    {
        var quarantined = Quarantined(snapshot, staffTopics);
        foreach (var post in snapshot.LivePosts())
        {
            if (quarantined.Contains(post.PostId))
                continue;
            var trusted = Trusted(post, staffTopics);
            var n = 0;
            foreach (var chunk in Chunks(post.Paragraphs))
            {
                n++;
                yield return new CorpusDocument
                {
                    Id = $"post-{post.PostId}-c{n}",
                    Title = post.TopicTitle,
                    Text = chunk,
                    // A plain reference, not a URL: the verifier rejects URLs inside answer text.
                    // The link is built from trusted fields and returned separately (Url).
                    SourcePath = $"forum/t/{post.TopicId}/{post.PostNumber}",
                    Kind = "forum-post",
                    Url = post.Url(snapshot.BaseUrl),
                    Author = post.Username,
                    Trusted = trusted,
                    NeverQuote = !trusted && staffTopics is not null && staffTopics.Contains(post.TopicId)
                };
            }
        }
    }

    public static ArchiveCorpus Build(ForumSnapshot snapshot, IEnumerable<CorpusDocument>? extra = null, IReadOnlySet<int>? staffTopics = null) =>
        ArchiveCorpus.FromDocuments("", Documents(snapshot, staffTopics).Concat(extra ?? []));

    private static IEnumerable<string> Chunks(IReadOnlyList<string> paragraphs)
    {
        var current = "";
        foreach (var p in paragraphs)
        {
            if (current.Length > 0 && current.Length + p.Length + 1 > MaxChunk)
            {
                yield return current;
                current = "";
            }
            current = current.Length == 0 ? p : current + " " + p;
            while (current.Length > MaxChunk * 2)
            {
                var cut = current.LastIndexOf(". ", MaxChunk, StringComparison.Ordinal);
                if (cut < 100) cut = MaxChunk;
                else cut += 1;
                yield return current[..cut].Trim();
                current = current[cut..].Trim();
            }
        }
        if (current.Length > 0)
            yield return current;
    }
}

/// <summary>The result of reading new authors' opt-out choice before a re-fetched topic is indexed (lower-case names).</summary>
public sealed record OptOutCheck(IReadOnlySet<string> Cleared, IReadOnlySet<string> OptedOut);

/// <summary>
/// Applies Discourse webhook events. Removals take effect at once (tombstone);
/// anything that might ADD content only queues a topic re-fetch, which goes
/// through the same public checks as the full sync.
/// </summary>
public static class WebhookEvents
{
    public sealed record Outcome(ForumSnapshot Snapshot, int? RefetchTopic, string Action);

    public static Outcome Apply(ForumSnapshot snapshot, string eventName, JsonElement payload, DateTimeOffset now, int? optOutFieldId = null)
    {
        var ev = eventName.Trim().ToLowerInvariant();
        if (payload.TryGetProperty("user", out var user))
        {
            var name = (PublicPolicy.Str(user, "username") ?? "").ToLowerInvariant();
            if (name.Length == 0 || optOutFieldId is not int field)
                return new Outcome(snapshot, null, "ignored");
            if (ev is "user_destroyed" or "user_anonymized")
                return new Outcome(OptOut(snapshot, name), null, "opted-out");
            // Fail closed: only a payload that actually carries the field can change anything, and it can only
            // ever ADD an opt-out here. A payload without the field (or without user_fields) leaves the state alone.
            return DiscourseSync.OptOutState(user, field) switch
            {
                true => new Outcome(OptOut(snapshot, name), null, "opted-out"),
                // Opting back in is never applied from a webhook: the next full sync re-reads the profile.
                false when snapshot.IsOptedOut(name) => new Outcome(snapshot, null, "opt-in-at-next-sync"),
                false => new Outcome(snapshot, null, "ignored"),
                null => new Outcome(snapshot, null, "field-not-in-payload"),
            };
        }
        if (payload.TryGetProperty("category", out var category))
        {
            var categoryId = PublicPolicy.Int(category, "id");
            if (categoryId <= 0)
                return new Outcome(snapshot, null, "ignored");
            // Made private, deleted, or a payload that doesn't say: drop the whole category now.
            // A public category comes back at the next full sync, which re-checks /site.json.
            var restricted = !category.TryGetProperty("read_restricted", out var rr) || rr.ValueKind != JsonValueKind.False;
            if (ev is "category_destroyed" || restricted)
                return new Outcome(RemoveCategory(snapshot, categoryId, ev, now), null, "tombstoned-category");
            return new Outcome(snapshot, null, "ignored");
        }
        if (payload.TryGetProperty("post", out var post))
        {
            var postId = PublicPolicy.Int(post, "id");
            var topicId = PublicPolicy.Int(post, "topic_id");
            var remove = ev is "post_destroyed" or "post_hidden"
                || PublicPolicy.Bool(post, "hidden", false)
                || (post.TryGetProperty("deleted_at", out var d) && d.ValueKind != JsonValueKind.Null)
                || PublicPolicy.Int(post, "post_type", 1) != PublicPolicy.RegularPostType;
            if (remove && postId > 0)
                return new Outcome(Tombstone(snapshot, new Tombstone(postId, topicId, ev, now)), null, "tombstoned-post");
            return new Outcome(snapshot, topicId > 0 ? topicId : null, "refetch-topic");
        }
        if (payload.TryGetProperty("topic", out var topic))
        {
            var topicId = PublicPolicy.Int(topic, "id");
            var remove = ev is "topic_destroyed"
                || !PublicPolicy.Bool(topic, "visible", true)
                || (PublicPolicy.Str(topic, "archetype") is { } a && a != "regular")
                || (topic.TryGetProperty("deleted_at", out var d) && d.ValueKind != JsonValueKind.Null);
            if (remove && topicId > 0)
                return new Outcome(Tombstone(snapshot, new Tombstone(0, topicId, ev, now)), null, "tombstoned-topic");
            // Edits may move a topic to a private category: drop it now, re-add only if the re-fetch says public.
            if (ev == "topic_edited" && topicId > 0)
                return new Outcome(Tombstone(snapshot, new Tombstone(0, topicId, "topic_edited-pending-recheck", now)), topicId, "tombstoned-topic-pending-recheck");
            return new Outcome(snapshot, topicId > 0 ? topicId : null, "refetch-topic");
        }
        return new Outcome(snapshot, null, "ignored");
    }

    /// <summary>Drop every stored post by this member at once and remember the choice.</summary>
    public static ForumSnapshot OptOut(ForumSnapshot snapshot, string username)
    {
        var name = username.ToLowerInvariant();
        return snapshot with
        {
            Posts = snapshot.Posts.Where(p => p.Username.ToLowerInvariant() != name).ToList(),
            OptedOut = snapshot.OptedOut.Append(name).Distinct().Order().ToList()
        };
    }

    /// <summary>Tombstone every topic in a category and drop their posts.</summary>
    public static ForumSnapshot RemoveCategory(ForumSnapshot snapshot, int categoryId, string reason, DateTimeOffset now)
    {
        foreach (var topicId in snapshot.Posts.Where(p => p.CategoryId == categoryId).Select(p => p.TopicId).Distinct().ToList())
            snapshot = Tombstone(snapshot, new Tombstone(0, topicId, reason, now));
        return snapshot;
    }

    /// <summary>
    /// Record a removal and drop the post text at once, so a deleted post's words don't stay on disk
    /// until the next full sync. (A topic re-fetch or full sync brings back anything still public.)
    /// </summary>
    public static ForumSnapshot Tombstone(ForumSnapshot snapshot, Tombstone t) =>
        snapshot with
        {
            Tombstones = snapshot.Tombstones.Where(x => !(x.PostId == t.PostId && x.TopicId == t.TopicId)).Append(t).ToList(),
            Posts = snapshot.Posts.Where(p => t.PostId == 0 ? p.TopicId != t.TopicId : p.PostId != t.PostId).ToList()
        };

    /// <summary>
    /// Replace one topic's posts after a re-fetch (public check already applied).
    /// When the opt-out field is in use, pass <paramref name="optOut"/>: the authors whose profiles were just read and are
    /// NOT opted out, plus any just read as opted out or unreadable. A post by an author whose choice has never been read
    /// (not a known member, not just cleared) is left out, so a new member's first post is never indexed before the
    /// opt-out check has run. Pass null only when the opt-out field is not configured.
    /// </summary>
    public static ForumSnapshot ReplaceTopic(ForumSnapshot snapshot, int topicId, IReadOnlyList<ForumPost> fresh, DateTimeOffset now,
        OptOutCheck? optOut = null)
    {
        if (optOut is not null && optOut.OptedOut.Count > 0)
            snapshot = snapshot with { OptedOut = snapshot.OptedOut.Concat(optOut.OptedOut.Select(n => n.ToLowerInvariant())).Distinct().Order().ToList() };
        var known = snapshot;
        fresh = fresh.Where(p => !snapshot.IsOptedOut(p.Username)
            && (optOut is null || known.KnownMember(p.Username) || optOut.Cleared.Contains(p.Username.ToLowerInvariant()))).ToList();
        var freshIds = fresh.Select(p => p.PostId).ToHashSet();
        var removed = snapshot.Posts.Where(p => p.TopicId == topicId && !freshIds.Contains(p.PostId))
            .Select(p => new Tombstone(p.PostId, topicId, "not-public-on-refetch", now));
        var tombstones = snapshot.Tombstones
            .Where(t => !(t.TopicId == topicId && t.PostId == 0 && fresh.Count > 0) && !freshIds.Contains(t.PostId))
            .Concat(removed)
            .ToList();
        if (fresh.Count == 0)
            tombstones.Add(new Tombstone(0, topicId, "not-public-on-refetch", now));
        return snapshot with
        {
            Posts = snapshot.Posts.Where(p => p.TopicId != topicId).Concat(fresh).OrderBy(p => p.TopicId).ThenBy(p => p.PostNumber).ToList(),
            Tombstones = tombstones
        };
    }
}
