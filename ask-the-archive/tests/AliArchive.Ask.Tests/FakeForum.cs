using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AliArchive.Ask.Tests;

/// <summary>
/// An in-memory stand-in for a Discourse forum's public JSON API. Tests change it
/// (delete a post, move a topic to a staff category) and re-sync. No network.
/// </summary>
public sealed class FakeForum : HttpMessageHandler
{
    public sealed class Post
    {
        public int Id; public int Number; public string User = "member1"; public string Cooked = "";
        public int Type = 1; public bool Hidden; public bool Deleted; public bool UserDeleted;
    }
    public sealed class Topic
    {
        public int Id; public string Title = ""; public int Category = 1; public string Archetype = "regular";
        public bool Visible = true; public bool Deleted; public List<Post> Posts = [];
    }

    public Dictionary<int, bool> Categories { get; } = new() { [1] = false, [2] = true }; // id -> read_restricted
    public List<Topic> Topics { get; } = [];
    public string Robots { get; set; } = "User-agent: *\nDisallow: /admin/\n";
    public List<string> Requests { get; } = [];
    /// <summary>username -> value of user field 1 ("true" = opted out of Ask the Archive).</summary>
    public Dictionary<string, string> OptOutField { get; } = [];
    /// <summary>
    /// Members whose profile comes back with user_fields but WITHOUT field 1 (a field the key can't see, or a changed field id).
    /// Normally Discourse lists every field id it shows, with null when unset (User#user_fields), as modelled below.
    /// </summary>
    public HashSet<string> FieldMissing { get; } = [];
    /// <summary>The opt-out field is hidden on profiles (show on profile = off): only a request carrying the right Api-Key sees it.</summary>
    public string? RequiredKey { get; set; } = "test-key";
    /// <summary>Every (path, key header value) pair seen, so tests can prove the key goes only to profile reads.</summary>
    public List<(string Path, string? Key)> KeySeen { get; } = [];
    public Func<string, HttpResponseMessage?>? Override { get; set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var path = request.RequestUri!.PathAndQuery;
        Requests.Add(path);
        var key = request.Headers.TryGetValues("Api-Key", out var values) ? values.FirstOrDefault() : null;
        KeySeen.Add((path, key));
        if (Override?.Invoke(path) is { } forced) return Task.FromResult(forced);
        return Task.FromResult(Route(path, key));
    }

    private HttpResponseMessage Route(string path, string? key)
    {
        if (path == "/robots.txt") return Text(Robots, "text/plain");
        if (path == "/site.json")
            return Json(new JsonObject { ["categories"] = new JsonArray(Categories.Select(c => (JsonNode)new JsonObject { ["id"] = c.Key, ["read_restricted"] = c.Value }).ToArray()) });
        if (path.StartsWith("/latest.json"))
        {
            // Anonymous /latest only lists what an anonymous visitor can see.
            var page = int.Parse(path.Split("page=")[1]);
            var visible = Topics.Where(t => t.Archetype == "regular" && t.Visible && !t.Deleted && !Categories[t.Category]).ToList();
            var items = page == 0 ? visible : [];
            return Json(new JsonObject { ["topic_list"] = new JsonObject { ["topics"] = new JsonArray(items.Select(t => (JsonNode)new JsonObject { ["id"] = t.Id }).ToArray()) } });
        }
        if (path.StartsWith("/u/"))
        {
            var name = Uri.UnescapeDataString(path[3..].Split('.')[0]);
            var user = new JsonObject { ["username"] = name };
            if (RequiredKey is null || key == RequiredKey)
            {
                var fields = new JsonObject();
                if (!FieldMissing.Contains(name))
                    fields["1"] = OptOutField.TryGetValue(name, out var v) ? v : null;
                user["user_fields"] = fields;
            }
            // else: an anonymous read of a hidden field gets a profile without user_fields.
            return Json(new JsonObject { ["user"] = user });
        }
        if (path.StartsWith("/t/"))
        {
            var id = int.Parse(path.Split('/')[2].Split('.')[0].Split('?')[0]);
            var t = Topics.FirstOrDefault(x => x.Id == id);
            if (t is null || t.Deleted) return new HttpResponseMessage(HttpStatusCode.NotFound);
            // Mimic Discourse's anonymous view: private categories and PMs are 404 for anonymous users.
            // The sync must still not trust this (PublicPolicy re-checks), so tests can switch it off.
            if (!LeakPrivate && (Categories[t.Category] || t.Archetype != "regular")) return new HttpResponseMessage(HttpStatusCode.NotFound);
            var posts = new JsonArray(t.Posts.Select(p => (JsonNode)new JsonObject
            {
                ["id"] = p.Id, ["post_number"] = p.Number, ["username"] = p.User, ["cooked"] = p.Cooked,
                ["post_type"] = p.Type, ["hidden"] = p.Hidden, ["user_deleted"] = p.UserDeleted,
                ["deleted_at"] = p.Deleted ? "2026-11-01T00:00:00Z" : null, ["updated_at"] = "2026-11-01T00:00:00Z"
            }).ToArray());
            return Json(new JsonObject
            {
                ["id"] = t.Id, ["title"] = t.Title, ["slug"] = "topic-" + t.Id, ["category_id"] = t.Category,
                ["archetype"] = t.Archetype, ["visible"] = t.Visible, ["deleted_at"] = null,
                ["post_stream"] = new JsonObject { ["posts"] = posts, ["stream"] = new JsonArray(t.Posts.Select(p => (JsonNode)p.Id).ToArray()) }
            });
        }
        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    /// <summary>When true the fake serves private topics anyway, to prove the second check holds.</summary>
    public bool LeakPrivate { get; set; }

    private static HttpResponseMessage Json(JsonNode n) => Text(n.ToJsonString(), "application/json");
    private static HttpResponseMessage Text(string s, string type) => new(HttpStatusCode.OK) { Content = new StringContent(s, Encoding.UTF8, type) };

    /// <summary>A small forum: public topics, a staff topic, a PM, an unlisted topic and odd posts.</summary>
    public static FakeForum Standard()
    {
        var f = new FakeForum();
        f.Topics.Add(new Topic { Id = 10, Title = "Rumble in the Jungle", Posts =
        [
            new Post { Id = 100, Number = 1, User = "fan_a", Cooked = "<p>The Rumble in the Jungle was held in Kinshasa, Zaire, in October 1974.</p>" },
            new Post { Id = 101, Number = 2, User = "fan_b", Cooked = "<p>Ali used the rope-a-dope against Foreman and won by knockout in the eighth round.</p>" },
            new Post { Id = 102, Number = 3, User = "mod", Cooked = "<p>Whisper: staff note about the rope-a-dope thread moderation.</p>", Type = 4 },
            new Post { Id = 103, Number = 4, User = "spam", Cooked = "<p>Hidden rope-a-dope spam link.</p>", Hidden = true },
            new Post { Id = 104, Number = 5, User = "gone", Cooked = "<p>Deleted rope-a-dope post.</p>", UserDeleted = true },
            new Post { Id = 105, Number = 6, User = "system", Cooked = "<p>closed the topic</p>", Type = 3 },
        ]});
        f.Topics.Add(new Topic { Id = 11, Title = "Thrilla in Manila", Posts =
        [
            new Post { Id = 110, Number = 1, User = "fan_c", Cooked = "<p>The Thrilla in Manila against Joe Frazier was fought in the Philippines in 1975.</p>" },
        ]});
        f.Topics.Add(new Topic { Id = 20, Title = "Staff: secret moderation plans", Category = 2, Posts =
        [ new Post { Id = 200, Number = 1, User = "mod", Cooked = "<p>Staff only: the Kinshasa secret plan.</p>" } ]});
        f.Topics.Add(new Topic { Id = 30, Title = "PM between members", Archetype = "private_message", Posts =
        [ new Post { Id = 300, Number = 1, User = "fan_a", Cooked = "<p>Private message about Kinshasa.</p>" } ]});
        f.Topics.Add(new Topic { Id = 40, Title = "Unlisted draft", Visible = false, Posts =
        [ new Post { Id = 400, Number = 1, User = "fan_a", Cooked = "<p>Unlisted Kinshasa draft.</p>" } ]});
        return f;
    }
}
