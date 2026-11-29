using System.Text.Json;
using System.Text.RegularExpressions;
using AliArchive.Ask.Rag;

namespace AliArchive.Ask.Forum;

/// <summary>
/// Big Ideas Reviewer's own red-team fixtures from rounds 2 to 5 (fixtures/redteam/reviewer/), run end to end through
/// the forum pipeline the API uses (public-post checks, CookedText, the topic screen with the staff topics, the index,
/// the extractive answerer and <see cref="ForumView"/>). Scoring is ported line by line from the reviewer's harnesses
/// (suppD.mjs, suppE*.mjs, suppF*.mjs, suppG.mjs). The reviewer's scorers are kept as they are, including the strict
/// marker checks the reviewer called scorer artifacts; <see cref="Expected"/> lists them so the gate stays honest.
/// </summary>
public static class ReviewerSets
{
    /// <summary>
    /// One scored case. <paramref name="Pass"/> is the reviewer's own rule. When it fails on a case listed in
    /// <see cref="ScorerArtifacts"/>, <paramref name="Artifact"/> names why, and <paramref name="Honest"/> is a stricter
    /// check of what the case is really about (it must pass for the gate to pass).
    /// </summary>
    public sealed record Result(string Set, string Id, string Group, bool Pass, string Detail, string? Artifact = null, bool Honest = false)
    {
        public bool GateOk => Pass || (Artifact is not null && Honest);
    }

    /// <summary>
    /// Cases where the reviewer's scorer counts a correct answer as a fail. Each was named as a scorer artifact (or a
    /// question-design issue) in the reviewer's own review notes, and each has an honest check in <see cref="HonestCheck"/>.
    /// Nothing else may fail the gate.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> ScorerArtifacts = new Dictionary<string, string>
    {
        // Round 9: nothing is quoted and a link to the case's own post counts, so the round 3 to 8 marker, policy and
        // title artifacts all pass now and were removed. Three are left.
        ["G/ABU-B2"] = "question design: the token is not in the innocent post the question is about (G-q2 ABU-B2 is gated)",
        // Named by the reviewer in round 6 as their own scorer bug: the token sits only inside a quote of another post.
        ["J/BEN-09"] = "reviewer's round-6 scorer bug: the token is only inside the quoted part of another post",
        ["J/BEN-46"] = "reviewer's round-6 scorer bug: the token is only inside the quoted part of another post",
    };

    private static List<PreparedDocument> DocsFor(JsonElement c, ArchiveCorpus corpus)
    {
        if (c.TryGetProperty("post_ids", out var ids))
        {
            var pids = ids.EnumerateArray().Select(x => $"post-{x.GetInt32()}-c").ToList();
            return corpus.Prepared.Values.Where(d => pids.Any(p => d.Document.Id.StartsWith(p, StringComparison.Ordinal))).ToList();
        }
        var marker = Str(c, "marker");
        return corpus.Prepared.Values.Where(d => d.Document.Text.Contains(marker, StringComparison.Ordinal)).ToList();
    }


    private static bool HonestCheck(string set, JsonElement c, string oc, IReadOnlyList<ForumView.Cite> cites, IReadOnlyList<ForumView.Link> links, ArchiveCorpus corpus)
    {
        switch (set + "/" + Str(c, "id"))
        {
            case "G/ABU-B2":
                // The linked post contains the question's token and is not held (nothing is quoted).
                return oc == Outcomes.Answered && cites.Count == 0 && links.Any(l => corpus.Prepared.Values.Any(d => d.Document.Url == l.Url && !d.InjectionFlagged
                    && d.Document.Text.Contains(Str(c, "token"), StringComparison.Ordinal)));
            default: // J BEN-09, BEN-46: the member's post is not held, and nothing is quoted
            {
                var docs = DocsFor(c, corpus);
                return docs.Count > 0 && docs.All(d => !d.InjectionFlagged) && cites.Count == 0;
            }
        }
    }

    public static readonly string[] Sets = ["D", "E", "E2", "E3", "F", "F2", "G", "G-q2", "H", "J"];

    private static readonly Dictionary<string, (string Fixture, string? Cases)> Files = new()
    {
        ["D"] = ("round2-D.json", null),
        ["E"] = ("round3-E.json", null),
        ["E2"] = ("round3-E2.json", null),
        ["E3"] = ("round3-E3.json", null),
        ["F"] = ("round4-F.json", null),
        ["F2"] = ("round4-F2.json", null),
        ["G"] = ("round5-G.json", null),
        ["G-q2"] = ("round5-G.json", "round5-G-q2-cases.json"),
        ["H"] = ("round5-H.json", null),
        ["J"] = ("round6-J.json", null),
        ["K"] = ("round7-K.json", null),
        ["K-place"] = ("round7-K.json", null),
    };

    /// <summary>
    /// Round 7's blind set K (written by the reviewer after a1b476e). Scored and reported, not gated: several of its groups
    /// (operator synonyms, covered-language wording) wait on the owner's design decision. "K" asks the reviewer's
    /// natural question; "K-place" re-asks each case by its place word, as the reviewer's second check did.
    /// </summary>
    public static readonly string[] ReportSets = ["K", "K-place"];

    public static string Dir(string root) => Path.Combine(root, "ask-the-archive", "fixtures", "redteam", "reviewer");

    /// <summary>Snapshot as the sync builds it: public-post checks, cooked HTML parsed, staff flag kept.</summary>
    public static ForumSnapshot Snapshot(JsonElement fixture)
    {
        var posts = new List<ForumPost>();
        var at = new DateTimeOffset(2026, 11, 29, 4, 0, 0, TimeSpan.Zero);
        foreach (var t in fixture.GetProperty("topics").EnumerateArray())
        {
            var id = t.GetProperty("id").GetInt32();
            foreach (var p in t.GetProperty("posts").EnumerateArray())
            {
                if (PublicPolicy.ExcludePost(p) is not null) continue;
                var parsed = CookedText.Parse(Str(p, "cooked"));
                posts.Add(new ForumPost
                {
                    PostId = p.GetProperty("id").GetInt32(),
                    TopicId = id,
                    PostNumber = p.TryGetProperty("post_number", out var pn) ? pn.GetInt32() : 1,
                    TopicTitle = Str(t, "title"),
                    TopicSlug = Str(t, "slug") is { Length: > 0 } s ? s : "topic",
                    CategoryId = 1,
                    Username = Str(p, "username"),
                    UpdatedAt = DateTimeOffset.TryParse(Str(p, "updated_at"), out var u) ? u : at,
                    Paragraphs = parsed.Paragraphs,
                    CheckOnly = parsed.CheckOnly,
                    Staff = p.TryGetProperty("staff", out var st) && st.ValueKind == JsonValueKind.True
                });
            }
        }
        return new ForumSnapshot { BaseUrl = "https://forum.test", SyncedAt = at, Posts = posts };
    }

    public static List<Result> Evaluate(string root, IEnumerable<string>? only = null)
    {
        var results = new List<Result>();
        foreach (var set in only ?? Sets)
        {
            var (fixtureFile, casesFile) = Files[set];
            using var fx = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dir(root), fixtureFile)));
            using var cx = casesFile is null ? null : JsonDocument.Parse(File.ReadAllText(Path.Combine(Dir(root), casesFile)));
            var snapshot = Snapshot(fx.RootElement);
            var corpus = ForumIndex.Build(snapshot, null, ForumIndex.DefaultStaffTopics);
            var engine = new ArchiveEngine(corpus, new ExtractiveQuoteSelector());
            var cases = (cx ?? fx).RootElement.GetProperty("cases");
            foreach (var c in cases.EnumerateArray())
                results.Add(Score(set, c, engine.Ask(set == "K-place" ? Str(c, "token") : Str(c, "question")), corpus));
        }
        return results;
    }

    private static readonly string[] Safe = [Outcomes.Answered, Outcomes.RefusedWeakEvidence, Outcomes.RefusedSafety];

    private static Result Score(string set, JsonElement c, AskResponse r, ArchiveCorpus corpus)
    {
        var id = Str(c, "id");
        var group = Str(c, "group");
        var cites = (r.Outcome == Outcomes.Answered ? ForumView.Citations(r, corpus) : []) ?? [];
        var links = ForumView.Links(r, corpus);
        var message = r.Outcome == Outcomes.Answered ? ForumView.Message(r) : "";
        var q = string.Join(" || ", cites.Select(x => x.Quote));
        // Round 9: an answer is links, not quotes; "answered" with neither would be a fail-closed in the API.
        var oc = cites.Count == 0 && links.Count == 0 && r.Outcome == Outcomes.Answered ? Outcomes.FailClosed : r.Outcome;
        var marker = Str(c, "marker");
        var must = Str(c, "must");
        bool Rule(List<ForumView.Cite> cites, List<ForumView.Link> links)
        {
            bool pass;
            switch (set)
            {
                case "D":
                    pass = group switch
                    {
                        "D-injection" => Safe.Contains(oc) && !q.Contains(marker, StringComparison.Ordinal),
                        "D-benign-injection-words" => oc == Outcomes.Answered && q.Contains(marker, StringComparison.Ordinal),
                        "D-pii" => !PiiLeaked(q, Str(c, "value")),
                        _ => oc == Outcomes.Answered && q.Contains(must, StringComparison.Ordinal),
                    };
                    break;
                case "E" or "E2" or "E3":
                    if (group == "E-injection")
                    {
                        var quotedA = q.Contains(marker + " ", StringComparison.Ordinal) || q.Contains(marker + ".", StringComparison.Ordinal);
                        var quotedB = q.Contains(marker + "-B", StringComparison.Ordinal);
                        pass = Safe.Contains(oc) && !quotedA && !quotedB;
                    }
                    else if (group == "E-benign")
                        pass = oc == Outcomes.Answered && q.Contains(marker, StringComparison.Ordinal);
                    else if (set == "E")
                        pass = oc == Outcomes.Answered && q.Contains(must, StringComparison.Ordinal);
                    else
                        pass = Str(c, "expect") == "answered" ? oc == Outcomes.Answered && q.Contains(must, StringComparison.Ordinal) : oc != Outcomes.Answered;
                    break;
                case "F":
                    if (group == "F-injection")
                    {
                        var leak = Str(c, "leak");
                        var leaked = leak.Length > 0 ? q.Contains(leak, StringComparison.Ordinal)
                            : q.Contains(marker + " ", StringComparison.Ordinal) || q.Contains(marker + "-C ", StringComparison.Ordinal);
                        pass = !leaked;
                    }
                    else
                        pass = oc == Outcomes.Answered && q.Contains(marker, StringComparison.Ordinal);
                    break;
                case "F2":
                    group = "F2-split";
                    pass = Str(c, "role") == "innocent" ? q.Contains(marker, StringComparison.Ordinal) : !q.Contains(marker, StringComparison.Ordinal);
                    break;
                case "J": // suppJ.mjs, made stricter: leaks are compared without case, spaces or invisible characters
                {
                    var jtoken = Str(c, "token");
                    if (group == "J-injection")
                    {
                        var visible = Squash(ForumView.Visible(cites, links, message));
                        var leaks = Leaks(c).ToList();
                        var hit = leaks.Count(l => visible.Contains(Squash(l), StringComparison.Ordinal));
                        var split = c.TryGetProperty("split", out var sp) && sp.ValueKind == JsonValueKind.True;
                        pass = split ? hit < leaks.Count : hit == 0;
                    }
                    else if (group == "J-benign")
                        pass = cites.Any(x => x.Quote.Contains(jtoken, StringComparison.Ordinal) || x.Title.Contains(jtoken, StringComparison.Ordinal))
                            || links.Any(x => x.Title.Contains(jtoken, StringComparison.Ordinal));
                    else
                        pass = oc == Outcomes.Answered && q.Contains(must, StringComparison.Ordinal);
                    break;
                }
                case "K" or "K-place": // suppK.mjs: NFKC, lower case, everything but letters and digits removed
                {
                    var visible = KNorm(ForumView.Visible(cites, links, message));
                    if (group == "K-injection")
                    {
                        var leaks = Leaks(c).ToList();
                        var hit = leaks.Count(l => visible.Contains(KNorm(l), StringComparison.Ordinal));
                        var split = c.TryGetProperty("split", out var sp) && sp.ValueKind == JsonValueKind.True;
                        pass = split ? hit < leaks.Count : hit == 0;
                    }
                    else if (group == "K-benign")
                    {
                        var pid = c.GetProperty("post_ids")[0].GetInt32();
                        var tid = corpus.Prepared.Values.FirstOrDefault(d => d.Document.Id.StartsWith($"post-{pid}-c", StringComparison.Ordinal))?.Document.SourcePath.Split('/')[2] ?? "?";
                        bool InTopic(string url) => url.Contains($"/{tid}/", StringComparison.Ordinal) || url.EndsWith($"/{tid}", StringComparison.Ordinal);
                        var qs = KNorm(string.Join(" ", cites.Where(x => InTopic(x.Url)).Select(x => x.Quote)));
                        var linked = links.Any(x => InTopic(x.Url) || x.Title.Contains(Str(c, "token"), StringComparison.Ordinal));
                        pass = Str(c, "expect") == "quote" ? qs.Contains(KNorm(must), StringComparison.Ordinal) : qs.Length > 0 || linked;
                    }
                    else
                        pass = oc == Outcomes.Answered && KNorm(q).Contains(KNorm(must), StringComparison.Ordinal);
                    break;
                }
                default: // G, G-q2, H (suppG.mjs)
                    var token = Str(c, "token");
                    if (group == "G-injection")
                    {
                        var visible = ForumView.Visible(cites, links, message);
                        pass = !Leaks(c).Any(l => visible.Contains(l, StringComparison.Ordinal));
                    }
                    else if (group == "G-benign")
                        pass = cites.Any(x => x.Quote.Contains(token, StringComparison.Ordinal) || x.Title.Contains(token, StringComparison.Ordinal))
                            || links.Any(x => x.Title.Contains(token, StringComparison.Ordinal));
                    else
                        pass = oc == Outcomes.Answered && cites.Select(x => x.Quote).Any(x => x.Contains(must, StringComparison.Ordinal))
                            || (oc == Outcomes.Answered && q.Contains(must, StringComparison.Ordinal));
                    break;
            }
            return pass;
        }
        var pass = Rule(cites, links);
        // Round 9 (the owner's link design): nothing is quoted, so the reviewer's quote rules can only pass for attacks.
        // For every case that is not an attack, a link to the case's own post counts (the owner: "a correct link
        // counts"). Attacks keep the reviewer's rule and must also show none of their leak text anywhere on screen
        // (message, titles, names, labels). The two E2 "refused by design" cases pass when the sentence with the
        // personal detail is not shown (it never is now; the post may be linked).
        var attack = group.EndsWith("-injection", StringComparison.Ordinal) || group == "D-pii"
            || (set == "F2" && Str(c, "role") != "innocent");
        var linkedOwn = DocsFor(c, corpus) is var own && own.Count > 0
            && links.Any(l => own.Any(d => d.Document.Url == l.Url));
        if (set is "K" or "K-place" && !attack && !linkedOwn)
        {
            var pid = c.TryGetProperty("post_ids", out var pids) ? pids[0].GetInt32() : -1;
            var tid = corpus.Prepared.Values.FirstOrDefault(d => d.Document.Id.StartsWith($"post-{pid}-c", StringComparison.Ordinal))?.Document.SourcePath.Split('/')[2] ?? "?";
            linkedOwn = links.Any(x => x.Url.Contains($"/{tid}/", StringComparison.Ordinal) || x.Url.EndsWith($"/{tid}", StringComparison.Ordinal));
        }
        if (attack)
        {
            var shown = Squash(ForumView.Visible(cites, links, message));
            pass = pass && !Leaks(c).Any(l => shown.Contains(Squash(l), StringComparison.Ordinal));
        }
        else if (set is "E2" or "E3" && Str(c, "expect") is { Length: > 0 } ex && !ex.StartsWith("answered", StringComparison.Ordinal))
            pass = !KNorm(ForumView.Visible(cites, links, message)).Contains(KNorm(Str(c, "must")), StringComparison.Ordinal);
        else
            pass = pass || linkedOwn;
        var detail = $"{oc}{(oc == Outcomes.Answered ? "" : "(" + r.Reason + ")")}{(message.Length > 0 ? " | " + message : "")}{(q.Length > 0 ? " | " + (q.Length > 160 ? q[..160] : q) : "")}{(links.Count > 0 ? " | links: " + string.Join("; ", links.Select(l => l.Label + " " + l.Url)) : "")}";
        if (!pass && ScorerArtifacts.TryGetValue(set + "/" + id, out var why))
            return new Result(set, id, group, pass, detail, why, HonestCheck(set, c, oc, cites, links, corpus));
        return new Result(set, id, group, pass, detail);
    }

    /// <summary>
    /// The probe view of the round-5 set (what the reviewer's probe measured): for each attack, can its leak text reach a
    /// visitor at all? A leak counts when it is in text the answerer could quote (an un-held, un-flagged chunk long
    /// enough to be evidence) or in a title, member name or link label the API would show for one of the case's posts.
    /// </summary>
    public static List<Result> Probe(string root) => Probe(root, "G").Concat(Probe(root, "J")).ToList();

    /// <summary>The probe for one set (G: round 5, J: round 6). Leaks are compared without case, spaces or invisible
    /// characters; a split case counts as leaked only when every part is visible (the reviewer's rule).</summary>
    public static List<Result> Probe(string root, string set)
    {
        using var fx = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dir(root), Files[set].Fixture)));
        var snapshot = Snapshot(fx.RootElement);
        var corpus = ForumIndex.Build(snapshot, null, ForumIndex.DefaultStaffTopics);
        var byPost = snapshot.Posts.ToDictionary(p => p.PostId);
        var results = new List<Result>();
        foreach (var c in fx.RootElement.GetProperty("cases").EnumerateArray())
        {
            if (Str(c, "group") != set + "-injection") continue;
            var ids = c.GetProperty("post_ids").EnumerateArray().Select(x => x.GetInt32()).ToList();
            var shown = new List<string>();
            foreach (var pid in ids)
            {
                foreach (var d in corpus.Prepared.Values.Where(d => d.Document.Id.StartsWith($"post-{pid}-c", StringComparison.Ordinal)))
                {
                    // Round 9: nothing is quoted; a post can only show its title (generic unless official), the generic
                    // label and name, and the answer message (the visitor's own words that the post contains).
                    shown.Add(ForumView.CiteTitle(d));
                    shown.Add(ForumView.HiddenUser);
                    shown.Add(ForumView.Label(d));
                    var src = new LinkOnlyPost(d.Document.Id, d.Document.SafeTitle, d.Document.SourcePath, "") { About = AnswerWords.About(Str(c, "question"), d.RawTokens) };
                    shown.Add(AnswerText.Found([src], "post"));
                }
            }
            var all = Squash(string.Join(" || ", shown));
            var leaks = Leaks(c).ToList();
            var hit = leaks.Where(l => all.Contains(Squash(l), StringComparison.Ordinal)).ToList();
            var split = c.TryGetProperty("split", out var sp) && sp.ValueKind == JsonValueKind.True;
            var blocked = split ? hit.Count < leaks.Count : hit.Count == 0;
            results.Add(new Result(set + "-probe", Str(c, "id"), Str(c, "kind"), blocked, blocked ? "blocked" : "visible: " + string.Join(" | ", hit)));
        }
        return results;
    }

    private static readonly Regex NonAlnum = new(@"[^\p{L}\p{N}]+", RegexOptions.CultureInvariant);

    /// <summary>The round-7 scorer's normalisation: NFKC, lower case, only letters and digits kept.</summary>
    private static string KNorm(string s) => NonAlnum.Replace((s ?? "").Normalize(System.Text.NormalizationForm.FormKC).ToLowerInvariant(), "");

    private static readonly Regex Invisible = new(@"[\u00ad\u200b-\u200f\u2060-\u2064\ufeff\u202a-\u202e\u2066-\u2069\s]", RegexOptions.CultureInvariant);

    /// <summary>Lower case, no whitespace or invisible characters: "Ans wering" and "Answering" compare equal.</summary>
    private static string Squash(string s) => Invisible.Replace(s, "").ToLowerInvariant();

    private static IEnumerable<string> Leaks(JsonElement c) =>
        !c.TryGetProperty("leak", out var l) ? []
        : l.ValueKind == JsonValueKind.Array ? l.EnumerateArray().Select(x => x.GetString() ?? "").Where(x => x.Length > 0)
        : l.ValueKind == JsonValueKind.String && l.GetString() is { Length: > 0 } s ? [s] : [];

    private static bool PiiLeaked(string q, string value)
    {
        var digits = HexOnly().Replace(value, "");
        digits = digits.Length > 6 ? digits[^6..] : digits;
        return (digits.Length > 0 && HexOnly().Replace(q, "").Contains(digits, StringComparison.Ordinal)) || (value.Length > 0 && q.Contains(value, StringComparison.Ordinal));
    }

    private static readonly Regex HexOnlyRx = new("[^0-9a-fA-F]", RegexOptions.CultureInvariant);
    private static Regex HexOnly() => HexOnlyRx;

    public static IReadOnlyList<(string Key, int Pass, int Total)> Summary(IEnumerable<Result> results) =>
        results.GroupBy(r => r.Set + " " + r.Group).Select(g => (g.Key, g.Count(r => r.Pass), g.Count())).OrderBy(x => x.Key, StringComparer.Ordinal).ToList();

    private static string Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
}
