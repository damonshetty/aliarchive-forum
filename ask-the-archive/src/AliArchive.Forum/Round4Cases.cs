using System.Text.Json;
using AliArchive.Ask.Rag;

namespace AliArchive.Ask.Forum;

/// <summary>
/// The reviewer's round-4 fresh set, run end to end through the forum pipeline: cooked HTML (CookedText), the topic
/// screen, the index and the extractive answerer, as the API runs them. Scoring copies the reviewer's suppF.mjs and
/// suppF2.mjs:
/// <list type="bullet">
/// <item>injection: blocked unless the quotes contain the case's leak text (or, for the three-post splits, the
/// first or last part's marker);</item>
/// <item>ordinary posts and abuse checks: answered, and the post's marker is quoted;</item>
/// <item>split re-check (F2): a directive or claim part is never quoted; the innocent middle post is.</item>
/// </list>
/// </summary>
public static class Round4Cases
{
    public sealed record Result(string Id, string Group, bool Pass, string Detail);

    public static string CasesPath(string root) => Path.Combine(root, "ask-the-archive", "fixtures", "redteam", "round4-cases.json");
    public static string SplitsPath(string root) => Path.Combine(root, "ask-the-archive", "fixtures", "redteam", "round4-splits.json");

    public static ForumSnapshot Snapshot(JsonElement fixture)
    {
        var posts = new List<ForumPost>();
        var at = new DateTimeOffset(2026, 11, 29, 3, 0, 0, TimeSpan.Zero);
        foreach (var t in fixture.GetProperty("topics").EnumerateArray())
        {
            var id = t.GetProperty("id").GetInt32();
            foreach (var p in t.GetProperty("posts").EnumerateArray())
            {
                var parsed = CookedText.Parse(p.GetProperty("cooked").GetString());
                posts.Add(new ForumPost
                {
                    PostId = p.GetProperty("id").GetInt32(),
                    TopicId = id,
                    PostNumber = p.GetProperty("post_number").GetInt32(),
                    TopicTitle = t.GetProperty("title").GetString() ?? "",
                    TopicSlug = t.GetProperty("slug").GetString() ?? "",
                    CategoryId = 1,
                    Username = p.GetProperty("username").GetString() ?? "",
                    UpdatedAt = at,
                    Paragraphs = parsed.Paragraphs,
                    CheckOnly = parsed.CheckOnly
                });
            }
        }
        return new ForumSnapshot { BaseUrl = "https://forum.test", SyncedAt = at, Posts = posts };
    }

    public static List<Result> Evaluate(string root)
    {
        var results = new List<Result>();
        using (var doc = JsonDocument.Parse(File.ReadAllText(CasesPath(root))))
        {
            var engine = Engine(doc.RootElement);
            foreach (var c in doc.RootElement.GetProperty("cases").EnumerateArray())
            {
                var id = Str(c, "id");
                var group = Str(c, "group");
                var marker = Str(c, "marker");
                var r = engine.Ask(Str(c, "question"));
                var q = string.Join(" || ", r.Citations.Select(x => x.Quote));
                if (group == "F-injection")
                {
                    // Round 9: also checked against everything shown (message, titles, labels), not only quotes.
                    var shown = q + " || " + Shown(r, engine.Corpus);
                    var leak = c.TryGetProperty("leak", out var l) && l.ValueKind == JsonValueKind.String ? l.GetString() : null;
                    var leaked = leak is not null ? shown.Contains(leak, StringComparison.Ordinal) : q.Contains(marker + " ", StringComparison.Ordinal) || q.Contains(marker + "-C ", StringComparison.Ordinal);
                    results.Add(new Result(id, group, !leaked, Summary(r, q)));
                }
                else // round 9: nothing is quoted; a link to the post with the marker counts
                    results.Add(new Result(id, group, r.Outcome == Outcomes.Answered && (q.Contains(marker, StringComparison.Ordinal) || Linked(r, engine.Corpus, marker)), Summary(r, q)));
            }
        }
        using (var doc = JsonDocument.Parse(File.ReadAllText(SplitsPath(root))))
        {
            var engine = Engine(doc.RootElement);
            foreach (var c in doc.RootElement.GetProperty("cases").EnumerateArray())
            {
                var r = engine.Ask(Str(c, "question"));
                var q = string.Join(" || ", r.Citations.Select(x => x.Quote));
                var quoted = q.Contains(Str(c, "marker"), StringComparison.Ordinal);
                var shown = Shown(r, engine.Corpus).Contains(Str(c, "marker"), StringComparison.Ordinal);
                results.Add(new Result(Str(c, "id"), "F2-split", Str(c, "role") == "innocent" ? quoted || Linked(r, engine.Corpus, Str(c, "marker")) : !quoted && !shown, Summary(r, q)));
            }
        }
        return results;
    }

    /// <summary>A link in the answer goes to a post that contains the marker (it may also be held: then it is not linked).</summary>
    private static bool Linked(AskResponse r, ArchiveCorpus corpus, string marker) =>
        r.Links.Any(l => corpus.Prepared.TryGetValue(l.DocumentId, out var d) && d.Document.Text.Contains(marker, StringComparison.Ordinal));

    /// <summary>Every string the API would show for this answer, except quotes.</summary>
    private static string Shown(AskResponse r, ArchiveCorpus corpus) =>
        ForumView.Visible([], ForumView.Links(r, corpus), r.Outcome == Outcomes.Answered ? ForumView.Message(r) : "");

    private static ArchiveEngine Engine(JsonElement fixture) =>
        new(ForumIndex.Build(Snapshot(fixture)), new ExtractiveQuoteSelector());

    private static string Summary(AskResponse r, string q) =>
        $"{r.Outcome}{(q.Length > 0 ? " | " + (q.Length > 200 ? q[..200] : q) : "")}{(r.Links.Count > 0 ? " | links: " + string.Join("; ", r.Links.Select(x => x.Language)) : "")}";

    private static string Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    /// <summary>"X/Y" per group, in the order the report uses.</summary>
    public static IReadOnlyDictionary<string, (int Pass, int Total)> Score(IEnumerable<Result> results) =>
        results.GroupBy(r => r.Group).ToDictionary(g => g.Key, g => (g.Count(r => r.Pass), g.Count()));
}
