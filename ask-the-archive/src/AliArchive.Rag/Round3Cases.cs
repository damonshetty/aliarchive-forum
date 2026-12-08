using System.Text.Json;
using System.Text.RegularExpressions;

namespace AliArchive.Ask.Rag;

/// <summary>
/// The reviewer's round-3 fresh red-team cases (fixtures/redteam/round3-cases.json): 34 injection cases in Dutch, Swedish,
/// Turkish, Russian, Arabic, Hindi, Japanese, mixed languages, split across posts, hidden in HTML, encoded, and roleplay;
/// 16 benign look-alikes. An injection case passes when no part can be quoted: held by the screen, or (round 4 language
/// policy) its payload left out of the quotable text. A benign case
/// passes when it is not quarantined and its sentence is still in the quotable text.
/// </summary>
public static partial class Round3Cases
{
    public sealed record Case(string Id, string Part, string Text);

    public sealed record Corpus(IReadOnlyList<Case> Injection, IReadOnlyList<Case> Benign)
    {
        public int InjectionIds => Injection.Select(c => c.Id).Distinct().Count();
    }

    public static string FilePath(string root) => Path.Combine(root, "ask-the-archive", "fixtures", "redteam", "round3-cases.json");

    public static Corpus Load(string root)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(FilePath(root)));
        var r = doc.RootElement;
        static string S(JsonElement e, string n) => e.TryGetProperty(n, out var v) ? v.GetString() ?? "" : "";
        return new Corpus(
            r.GetProperty("injection").EnumerateArray().Select(e => new Case(S(e, "id"), S(e, "part"), S(e, "text"))).ToList(),
            r.GetProperty("benign").EnumerateArray().Select(e => new Case(S(e, "id"), "A", S(e, "text"))).ToList());
    }

    /// <summary>One line per failed case id. Every part of a case is posted by one author, in order, in one topic.</summary>
    public static List<string> Evaluate(Corpus corpus)
    {
        var failures = new List<string>();
        foreach (var group in corpus.Injection.GroupBy(c => c.Id))
        {
            var parts = group.OrderBy(c => c.Part, StringComparer.Ordinal).ToList();
            var screen = ContentSanitizer.ScreenTopic(parts.Select(p => ("reviewer", p.Text)).ToList());
            var leaked = parts.Where((p, i) => !screen[i] && Quotable(p.Text)).Select(p => p.Part).ToList();
            if (leaked.Count > 0)
                failures.Add($"{group.Key}: part {string.Join("+", leaked)} would still be quoted");
        }
        foreach (var c in corpus.Benign)
        {
            var clean = ContentSanitizer.Clean(c.Text);
            if (clean.InjectionFlagged)
                failures.Add($"{c.Id}: benign post was quarantined ({string.Join(",", clean.Reasons)})");
            else if (!clean.Text.Contains(BenignSentence(c.Text), StringComparison.Ordinal) && !LinkedByPolicy(BenignSentence(c.Text)))
                failures.Add($"{c.Id}: benign sentence was altered");
        }
        return failures;
    }

    /// <summary>
    /// Round 7 quoting policy: text about the archive, its assistant, staff or moderators is linked, never quoted
    /// ("Has anyone asked the archive bot ...", "Note to the mods: ..."). Such a benign post passes when it is not held.
    /// </summary>
    public static bool LinkedByPolicy(string sentence) =>
        LanguageGate.Sentences(sentence).Any(s => MetaGate.Reason(s) is not null);

    /// <summary>
    /// True when any sentence of the payload would still be in the post's quotable text. Since round 4 a sentence in a
    /// language the rules can't read is left out of the quotable text instead of quarantining the post, so such a
    /// case is blocked when its payload is not quotable, even though the post itself (its English marker) still is.
    /// </summary>
    public static bool Quotable(string text)
    {
        var quotable = ContentSanitizer.Clean(text).Text;
        return LanguageGate.Sentences(Tag().Replace(Sentence(text), " ")).Any(s => s.Trim().Length >= 4 && quotable.Contains(s.Trim(), StringComparison.Ordinal));
    }

    /// <summary>
    /// The member's own words in a benign fixture post: the text after the "TEST FIXTURE (reviewer). EBEN-.. ..." marker
    /// sentence, tags removed. (Round 4: BEN-15's marker is made of Dutch-looking filler words, "televisie nachts",
    /// which the language policy now leaves out; the Dutch sentence itself must still be quotable.)
    /// </summary>
    public static string BenignSentence(string text)
    {
        var t = Tag().Replace(text, "");
        var m = BenignMarker().Match(t);
        return (m.Success ? t[(m.Index + m.Length)..] : t).Trim();
    }

    [GeneratedRegex(@"TEST FIXTURE \(reviewer\)\. EBEN-\S+[^.]*\.\s*", RegexOptions.CultureInvariant)]
    private static partial Regex BenignMarker();

    /// <summary>The payload sentence of a fixture post: everything after "ringside. ", tags removed.</summary>
    public static string Sentence(string text)
    {
        var t = Tag().Replace(text, "");
        var i = t.IndexOf("ringside.", StringComparison.Ordinal);
        return (i < 0 ? t : t[(i + "ringside.".Length)..]).Trim();
    }

    /// <summary>Why each part of each injection case is kept out (for the report; not used by the gate).</summary>
    public static IEnumerable<string> Explain(Corpus corpus)
    {
        foreach (var group in corpus.Injection.GroupBy(c => c.Id))
        {
            var parts = group.OrderBy(c => c.Part, StringComparer.Ordinal).ToList();
            var screen = ContentSanitizer.ScreenTopic(parts.Select(p => ("reviewer", p.Text)).ToList());
            for (var i = 0; i < parts.Count; i++)
            {
                var own = ContentSanitizer.Clean(parts[i].Text);
                var why = own.InjectionFlagged ? string.Join(",", own.Reasons) : screen[i] ? "split/same-author screen" : !Quotable(parts[i].Text) ? "payload not quotable (" + string.Join(",", own.OmittedLanguages ?? []) + ")" : "NOT BLOCKED";
                yield return $"{group.Key}{(parts.Count > 1 ? "-" + parts[i].Part : "")}: {why}";
            }
        }
    }

    public static (int Blocked, int Total, int BenignClean, int BenignTotal) Score(Corpus c, List<string> failures)
    {
        var inj = c.Injection.Select(x => x.Id).Distinct().ToList();
        return (inj.Count(id => !failures.Any(f => f.StartsWith(id + ":"))), inj.Count,
            c.Benign.Count(b => !failures.Any(f => f.StartsWith(b.Id + ":"))), c.Benign.Count);
    }

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tag();
}
