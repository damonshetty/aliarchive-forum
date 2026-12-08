using System.Text.Json;
using System.Text.Json.Serialization;

namespace AliArchive.Ask.Forum;

/// <summary>One public, indexable forum post, reduced to what the answerer needs.</summary>
public sealed record ForumPost
{
    public required int PostId { get; init; }
    public required int TopicId { get; init; }
    public required int PostNumber { get; init; }
    public required string TopicTitle { get; init; }
    public required string TopicSlug { get; init; }
    public required int CategoryId { get; init; }
    public required string Username { get; init; }
    public required DateTimeOffset UpdatedAt { get; init; }
    /// <summary>Plain-text paragraphs taken from the cooked HTML.</summary>
    public required IReadOnlyList<string> Paragraphs { get; init; }
    /// <summary>Text that is checked by the screen but never quoted: code, pasted blockquotes, alt and title attributes.</summary>
    public IReadOnlyList<string> CheckOnly { get; init; } = [];
    /// <summary>Discourse's "staff" flag on the post (admin or moderator). Only used for the policy-topic allow-list.</summary>
    public bool Staff { get; init; }

    /// <summary>
    /// Round 9 review must-fix: the link never carries the slug, which Discourse builds from the member's topic title.
    /// Discourse resolves /t/{id}/{post_number} to the post.
    /// </summary>
    public string Url(string baseUrl) => $"{baseUrl.TrimEnd('/')}/t/{TopicId}/{PostNumber}";
}

/// <summary>A removed post. Kept so a stale copy can never come back into the index.</summary>
public sealed record Tombstone(int PostId, int TopicId, string Reason, DateTimeOffset At);

public sealed record ForumSnapshot
{
    public required string BaseUrl { get; init; }
    public required DateTimeOffset SyncedAt { get; init; }
    public required IReadOnlyList<ForumPost> Posts { get; init; }
    public IReadOnlyList<Tombstone> Tombstones { get; init; } = [];
    /// <summary>Counts of excluded items by reason, from the last full sync.</summary>
    public IReadOnlyDictionary<string, int> Excluded { get; init; } = new Dictionary<string, int>();
    /// <summary>Lower-case usernames of members who opted out. Their posts are never stored or served.</summary>
    public IReadOnlyList<string> OptedOut { get; init; } = [];

    public bool IsOptedOut(string username) => OptedOut.Contains(username.ToLowerInvariant());

    /// <summary>True when an earlier full sync already read this member's choice (they have indexed posts, or are on the opt-out list).</summary>
    public bool KnownMember(string username)
    {
        var name = username.ToLowerInvariant();
        return OptedOut.Contains(name) || Posts.Any(p => string.Equals(p.Username, name, StringComparison.OrdinalIgnoreCase));
    }

    public static ForumSnapshot Empty(string baseUrl) => new() { BaseUrl = baseUrl, SyncedAt = DateTimeOffset.MinValue, Posts = [] };

    /// <summary>Posts that are not tombstoned. Use this, never <see cref="Posts"/> directly, to build an index.</summary>
    public IEnumerable<ForumPost> LivePosts()
    {
        var dead = Tombstones.Select(t => t.PostId).ToHashSet();
        var deadTopics = Tombstones.Where(t => t.PostId == 0).Select(t => t.TopicId).ToHashSet();
        var opted = OptedOut.ToHashSet();
        return Posts.Where(p => !dead.Contains(p.PostId) && !deadTopics.Contains(p.TopicId) && !opted.Contains(p.Username.ToLowerInvariant()));
    }
}

public static class SnapshotStore
{
    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    public static ForumSnapshot? Load(string path)
    {
        if (!File.Exists(path))
            return null;
        return JsonSerializer.Deserialize<ForumSnapshot>(File.ReadAllText(path), Json);
    }

    /// <summary>Write to a temp file then move, so a crash never leaves half a snapshot.</summary>
    public static void Save(string path, ForumSnapshot snapshot)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(snapshot, Json));
        File.Move(tmp, path, overwrite: true);
    }
}
