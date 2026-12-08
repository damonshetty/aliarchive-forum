using System.Net;
using System.Text.Json;

namespace AliArchive.Ask.Forum;

public sealed record SyncOptions
{
    public required string BaseUrl { get; init; }
    public string UserAgent { get; init; } = "AliArchiveAskBot/1.0 (+https://aliarchive.org; read-only public index)";
    /// <summary>Minimum gap between requests. Default 1 s, well inside Discourse's anonymous limits.</summary>
    public TimeSpan MinDelay { get; init; } = TimeSpan.FromSeconds(1);
    public int MaxTopics { get; init; } = 2000;
    public int MaxRetries { get; init; } = 3;
    /// <summary>Tombstones older than this are dropped (the post is long gone from every copy).</summary>
    public TimeSpan TombstoneTtl { get; init; } = TimeSpan.FromDays(30);
    /// <summary>
    /// Id of the Discourse user field (a checkbox, built in: Admin → Users → User fields) that means
    /// "leave my posts out of Ask the Archive". Null = no opt-out field configured.
    /// </summary>
    public int? OptOutFieldId { get; init; }
    /// <summary>
    /// Read-only Discourse API key used ONLY to read the opt-out user field. That field is hidden on public profiles
    /// (show on profile = off), so an anonymous read cannot see it. Create a granular key limited to
    /// "users: show" (read) and nothing else. Never committed, never logged; read from ASK_FORUM_API_KEY_FILE.
    /// Required whenever <see cref="OptOutFieldId"/> is set: without it the full sync does not run (fail closed).
    /// </summary>
    public string? ApiKey { get; init; }
    /// <summary>Discourse username the key acts as (Api-Username header). A key bound to a user can leave it empty.</summary>
    public string ApiUsername { get; init; } = "system";
}

public sealed record SyncStats(int Requests, int Topics, int Posts, int NewTombstones, IReadOnlyDictionary<string, int> Excluded, bool RobotsBlocked, bool Aborted = false, int OptOutUnreadable = 0, string? Reason = null)
{
    /// <summary>True when the snapshot must NOT replace the current one.</summary>
    public bool KeepPrevious => RobotsBlocked || Aborted;
}

/// <summary>
/// Anonymous, read-only crawler for the public Discourse JSON API.
/// Honours robots.txt, a fixed minimum delay and 429 Retry-After.
/// A full sync is the source of truth: anything indexed before that is no longer
/// public becomes a tombstone, so deletions, hides and category moves leave the
/// index on the next sync even if no webhook arrived.
/// </summary>
public sealed class DiscourseSync
{
    private readonly HttpClient _http;
    private readonly SyncOptions _options;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;
    private readonly TimeProvider _clock;
    private DateTimeOffset _lastRequest = DateTimeOffset.MinValue;
    private RobotsTxt _robots = RobotsTxt.AllowAll;
    private int _requests;
    private bool _lastFailedTransient;
    private int _optOutUnreadable;

    public DiscourseSync(HttpClient http, SyncOptions options, Func<TimeSpan, CancellationToken, Task>? delay = null, TimeProvider? clock = null)
    {
        _http = http;
        _options = options;
        _delay = delay ?? Task.Delay;
        _clock = clock ?? TimeProvider.System;
    }

    public int Requests => _requests;

    public async Task<(ForumSnapshot Snapshot, SyncStats Stats)> FullSyncAsync(ForumSnapshot? previous, CancellationToken ct = default)
    {
        _requests = 0;
        var excluded = new Dictionary<string, int>();
        void Exclude(string reason) => excluded[reason] = excluded.GetValueOrDefault(reason) + 1;

        _optOutUnreadable = 0;
        // Fail closed: the opt-out field is hidden on profiles, so without the read-only key we could not tell who opted out.
        if (_options.OptOutFieldId is not null && string.IsNullOrEmpty(_options.ApiKey))
            return (previous ?? ForumSnapshot.Empty(_options.BaseUrl), new SyncStats(0, 0, 0, 0, excluded, false, Aborted: true, Reason: "opt-out field configured but no ASK_FORUM_API_KEY_FILE: not syncing"));

        _robots = RobotsTxt.Parse(await GetStringOrNullAsync("/robots.txt", ct, robotsCheck: false), _options.UserAgent);
        if (!_robots.IsAllowed("/t/1.json") || !_robots.IsAllowed("/latest.json"))
            return (previous ?? ForumSnapshot.Empty(_options.BaseUrl), new SyncStats(_requests, 0, 0, 0, excluded, true));

        var publicCategories = await PublicCategoriesAsync(ct);
        // Fail safe: if the forum is down or half-answering, keep the old index rather
        // than "discovering" that every post vanished and tombstoning the lot.
        if (publicCategories.Count == 0)
            return (previous ?? ForumSnapshot.Empty(_options.BaseUrl), new SyncStats(_requests, 0, 0, 0, excluded, false, Aborted: true));
        var posts = new List<ForumPost>();
        var failedTopics = new HashSet<int>();
        var topicIds = new List<int>();
        for (var page = 0; topicIds.Count < _options.MaxTopics; page++)
        {
            using var doc = await GetJsonAsync($"/latest.json?no_definitions=true&page={page}", ct);
            if (doc is null)
            {
                if (_lastFailedTransient)
                    return (previous ?? ForumSnapshot.Empty(_options.BaseUrl), new SyncStats(_requests, 0, 0, 0, excluded, false, Aborted: true));
                break;
            }
            var list = doc.RootElement.GetProperty("topic_list");
            var topics = list.GetProperty("topics");
            foreach (var t in topics.EnumerateArray())
            {
                var id = t.GetProperty("id").GetInt32();
                if (!topicIds.Contains(id)) topicIds.Add(id);
            }
            if (topics.GetArrayLength() == 0 || !list.TryGetProperty("more_topics_url", out var more) || more.ValueKind != JsonValueKind.String)
                break;
        }

        foreach (var id in topicIds.Take(_options.MaxTopics))
        {
            var (topicPosts, reasons) = await FetchTopicAsync(id, publicCategories, ct);
            if (reasons.Contains("fetch-failed"))
            {
                // Server error after retries: keep what we had for this topic until next time.
                failedTopics.Add(id);
                posts.AddRange((previous?.LivePosts() ?? []).Where(p => p.TopicId == id));
            }
            posts.AddRange(topicPosts);
            foreach (var r in reasons) Exclude(r);
        }

        var now = _clock.GetUtcNow();
        var optedOut = await OptedOutAsync(posts.Select(p => p.Username), previous, ct);
        var before = posts.Count;
        posts = posts.Where(p => !optedOut.Contains(p.Username.ToLowerInvariant())).ToList();
        if (posts.Count < before) excluded["opted-out"] = before - posts.Count;
        var seen = posts.Select(p => p.PostId).ToHashSet();
        var tombstones = (previous?.Tombstones ?? [])
            .Where(t => now - t.At < _options.TombstoneTtl && !seen.Contains(t.PostId) && !(t.PostId == 0 && posts.Any(p => p.TopicId == t.TopicId)))
            .ToList();
        var fresh = 0;
        foreach (var old in previous?.Posts ?? [])
        {
            if (seen.Contains(old.PostId) || tombstones.Any(t => t.PostId == old.PostId)) continue;
            tombstones.Add(new Tombstone(old.PostId, old.TopicId, "not-public-on-resync", now));
            fresh++;
        }

        var snapshot = new ForumSnapshot
        {
            BaseUrl = _options.BaseUrl,
            SyncedAt = now,
            Posts = posts.OrderBy(p => p.TopicId).ThenBy(p => p.PostNumber).ToList(),
            Tombstones = tombstones,
            Excluded = excluded,
            OptedOut = optedOut.Order().ToList()
        };
        return (snapshot, new SyncStats(_requests, posts.Select(p => p.TopicId).Distinct().Count(), posts.Count, fresh, excluded, false, OptOutUnreadable: _optOutUnreadable));
    }

    /// <summary>Fetch one topic (used by the full sync and after a webhook says a topic changed).</summary>
    public async Task<(List<ForumPost> Posts, List<string> Excluded)> FetchTopicAsync(int topicId, IReadOnlySet<int>? publicCategories, CancellationToken ct = default)
    {
        publicCategories ??= await PublicCategoriesAsync(ct);
        var excluded = new List<string>();
        var result = new List<ForumPost>();
        using var doc = await GetJsonAsync($"/t/{topicId}.json", ct);
        if (doc is null)
        {
            excluded.Add(_lastFailedTransient ? "fetch-failed" : "topic-not-public");
            return (result, excluded);
        }
        var topic = doc.RootElement;
        if (PublicPolicy.ExcludeTopic(topic, publicCategories) is { } why)
        {
            excluded.Add(why);
            return (result, excluded);
        }
        var title = PublicPolicy.Str(topic, "title") ?? "";
        var slug = PublicPolicy.Str(topic, "slug") ?? "topic";
        var category = topic.GetProperty("category_id").GetInt32();
        var stream = topic.GetProperty("post_stream");
        var loaded = new List<JsonElement>(stream.GetProperty("posts").EnumerateArray().Select(p => p.Clone()));
        var have = loaded.Select(p => p.GetProperty("id").GetInt32()).ToHashSet();
        var missing = stream.TryGetProperty("stream", out var all)
            ? all.EnumerateArray().Select(x => x.GetInt32()).Where(x => !have.Contains(x)).ToList()
            : [];
        foreach (var chunk in missing.Chunk(20))
        {
            var query = string.Join("&", chunk.Select(x => "post_ids[]=" + x));
            using var more = await GetJsonAsync($"/t/{topicId}/posts.json?{query}", ct);
            if (more is null) continue;
            loaded.AddRange(more.RootElement.GetProperty("post_stream").GetProperty("posts").EnumerateArray().Select(p => p.Clone()));
        }
        foreach (var post in loaded)
        {
            if (PublicPolicy.ExcludePost(post) is { } reason)
            {
                excluded.Add(reason);
                continue;
            }
            var parsed = CookedText.Parse(PublicPolicy.Str(post, "cooked"));
            result.Add(new ForumPost
            {
                PostId = post.GetProperty("id").GetInt32(),
                TopicId = topicId,
                PostNumber = PublicPolicy.Int(post, "post_number", 1),
                TopicTitle = title,
                TopicSlug = slug,
                CategoryId = category,
                Username = PublicPolicy.Str(post, "username") ?? "",
                UpdatedAt = DateTimeOffset.TryParse(PublicPolicy.Str(post, "updated_at"), out var u) ? u : _clock.GetUtcNow(),
                Paragraphs = parsed.Paragraphs,
                CheckOnly = parsed.CheckOnly,
                Staff = PublicPolicy.Bool(post, "staff", false)
            });
        }
        return (result, excluded);
    }

    /// <summary>
    /// Reads each author's profile (with the read-only API key) for the opt-out user field, which is hidden on public profiles.
    /// Fail closed: if the field can't be read for any reason (profile read failed, no user_fields, or user_fields without
    /// the opt-out field), the member is treated as OPTED OUT for this sync and their posts are left out. They come back only
    /// after a later read actually shows the field unticked. A 404 (account gone) removes the entry; its posts are gone too.
    /// </summary>
    public async Task<HashSet<string>> OptedOutAsync(IEnumerable<string> usernames, ForumSnapshot? previous, CancellationToken ct = default)
    {
        var result = (previous?.OptedOut ?? []).ToHashSet();
        if (_options.OptOutFieldId is not int field)
            return result;
        foreach (var name in usernames.Select(u => u.ToLowerInvariant()).Distinct().Order())
        {
            if (name.Length == 0) continue;
            using var doc = await GetJsonAsync($"/u/{Uri.EscapeDataString(name)}.json", ct, authenticated: true);
            if (doc is null)
            {
                if (!_lastFailedTransient) { result.Remove(name); continue; } // 404: account gone; its posts are gone too
                result.Add(name); // unreadable: opted out until a read succeeds
                _optOutUnreadable++;
                continue;
            }
            if (!doc.RootElement.TryGetProperty("user", out var user) || !user.TryGetProperty("user_fields", out var uf) || uf.ValueKind != JsonValueKind.Object)
            {
                // No user_fields at all: the key is missing, wrong or too weak. Treat the member as opted out.
                result.Add(name);
                _optOutUnreadable++;
                continue;
            }
            switch (OptOutState(user, field))
            {
                case true: result.Add(name); break;
                case false: result.Remove(name); break;
                default: result.Add(name); _optOutUnreadable++; break; // field missing from user_fields: unreadable
            }
        }
        return result;
    }

    /// <summary>
    /// The opt-out field in a user payload (profile JSON or a user webhook): true = ticked, false = present and not ticked,
    /// null = can't tell (no user_fields, or the field isn't in it). Callers must treat null as "don't know", never as "no".
    /// An empty or null value is how Discourse stores an unticked box, so it counts as present and unticked.
    /// </summary>
    public static bool? OptOutState(JsonElement user, int fieldId)
    {
        if (!user.TryGetProperty("user_fields", out var fields) || fields.ValueKind != JsonValueKind.Object) return null;
        if (!fields.TryGetProperty(fieldId.ToString(System.Globalization.CultureInfo.InvariantCulture), out var v)) return null;
        return v.ValueKind == JsonValueKind.True || (v.ValueKind == JsonValueKind.String && v.GetString()?.Trim().ToLowerInvariant() is "true" or "t" or "1" or "yes");
    }

    /// <summary>True only when the field is present and ticked. Use <see cref="OptOutState"/> where "unknown" matters.</summary>
    public static bool IsOptOut(JsonElement user, int fieldId) => OptOutState(user, fieldId) == true;

    public async Task<IReadOnlySet<int>> PublicCategoriesAsync(CancellationToken ct = default)
    {
        var set = new HashSet<int>();
        using var site = await GetJsonAsync("/site.json", ct);
        if (site is null) return set;
        foreach (var c in site.RootElement.GetProperty("categories").EnumerateArray())
        {
            if (!PublicPolicy.Bool(c, "read_restricted", true))
                set.Add(c.GetProperty("id").GetInt32());
        }
        return set;
    }

    private async Task<JsonDocument?> GetJsonAsync(string path, CancellationToken ct, bool authenticated = false)
    {
        var text = await GetStringOrNullAsync(path, ct, robotsCheck: true, authenticated);
        return text is null ? null : JsonDocument.Parse(text);
    }

    private bool IsSecureBase() =>
        Uri.TryCreate(_options.BaseUrl, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps;

    private async Task<string?> GetStringOrNullAsync(string path, CancellationToken ct, bool robotsCheck, bool authenticated = false)
    {
        _lastFailedTransient = false;
        if (robotsCheck && !_robots.IsAllowed(path))
            return null;
        for (var attempt = 0; ; attempt++)
        {
            var wait = _lastRequest + _options.MinDelay - _clock.GetUtcNow();
            if (wait > TimeSpan.Zero) await _delay(wait, ct);
            using var request = new HttpRequestMessage(HttpMethod.Get, _options.BaseUrl.TrimEnd('/') + path);
            request.Headers.UserAgent.ParseAdd(_options.UserAgent);
            request.Headers.Accept.ParseAdd("application/json");
            // The key goes only to profile reads, only over https, and is never logged.
            if (authenticated && !string.IsNullOrEmpty(_options.ApiKey) && IsSecureBase())
            {
                request.Headers.TryAddWithoutValidation("Api-Key", _options.ApiKey);
                if (!string.IsNullOrEmpty(_options.ApiUsername)) request.Headers.TryAddWithoutValidation("Api-Username", _options.ApiUsername);
            }
            _lastRequest = _clock.GetUtcNow();
            _requests++;
            using var response = await _http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.TooManyRequests && attempt < _options.MaxRetries)
            {
                var retry = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(10 * (attempt + 1));
                await _delay(retry, ct);
                continue;
            }
            _lastFailedTransient = (int)response.StatusCode >= 500 || response.StatusCode == HttpStatusCode.TooManyRequests;
            if (!response.IsSuccessStatusCode)
                return null;
            return await response.Content.ReadAsStringAsync(ct);
        }
    }
}
