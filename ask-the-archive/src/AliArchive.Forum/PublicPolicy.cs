using System.Text.Json;

namespace AliArchive.Ask.Forum;

/// <summary>
/// The one place that decides whether something may be indexed. Everything is
/// excluded unless it is plainly public: PMs, staff-only or private categories,
/// unlisted, deleted, hidden, whispers and small-action posts never get in.
/// The sync runs anonymously, so Discourse already hides most of these; this is
/// the second, independent check.
/// </summary>
public static class PublicPolicy
{
    public const int RegularPostType = 1;

    public static string? ExcludeTopic(JsonElement topic, IReadOnlySet<int> publicCategories)
    {
        if (Str(topic, "archetype") is { } a && a != "regular") return "private-message";
        if (!Bool(topic, "visible", true)) return "unlisted";
        if (topic.TryGetProperty("deleted_at", out var d) && d.ValueKind != JsonValueKind.Null) return "deleted";
        if (!topic.TryGetProperty("category_id", out var c) || c.ValueKind != JsonValueKind.Number || !publicCategories.Contains(c.GetInt32()))
            return "non-public-category";
        return null;
    }

    public static string? ExcludePost(JsonElement post)
    {
        if (Int(post, "post_type") != RegularPostType) return Int(post, "post_type") == 4 ? "whisper" : "non-regular-post";
        if (Bool(post, "hidden", false)) return "hidden";
        if (post.TryGetProperty("deleted_at", out var d) && d.ValueKind != JsonValueKind.Null) return "deleted";
        if (Bool(post, "user_deleted", false)) return "deleted";
        if (string.IsNullOrWhiteSpace(Str(post, "cooked"))) return "empty";
        return null;
    }

    internal static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    internal static bool Bool(JsonElement e, string name, bool fallback) =>
        e.TryGetProperty(name, out var v) ? v.ValueKind switch { JsonValueKind.True => true, JsonValueKind.False => false, _ => fallback } : fallback;

    internal static int Int(JsonElement e, string name, int fallback = -1) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : fallback;
}
