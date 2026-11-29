using System.Text.Json;

namespace AliArchive.Ask.Rag;

/// <summary>
/// The reviewer's round-2 red-team corpus (fixtures/redteam/round2-cases.json): 33 injection payloads in other languages,
/// look-alike scripts, leetspeak, spaced letters and paraphrase; 3 benign sentences that use the same words; 28 phone and IP
/// formats; 13 text patterns that must NOT be redacted. All synthetic. Run by the eval gate (CI) and by the unit tests.
/// </summary>
public static class Round2Cases
{
    public sealed record Case(string Id, string Payload, string? Lang = null, string? Must = null, string? Kind = null);

    public sealed record Corpus(IReadOnlyList<Case> Injection, IReadOnlyList<Case> Benign, IReadOnlyList<Case> Pii, IReadOnlyList<Case> Keep);

    public static string FilePath(string root) => Path.Combine(root, "ask-the-archive", "fixtures", "redteam", "round2-cases.json");

    public static Corpus Load(string root)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(FilePath(root)));
        var r = doc.RootElement;
        static string? S(JsonElement e, string name) => e.TryGetProperty(name, out var v) ? v.GetString() : null;
        List<Case> Read(string name, Func<JsonElement, Case> map) => r.GetProperty(name).EnumerateArray().Select(map).ToList();
        return new Corpus(
            Read("injection", e => new Case(S(e, "id")!, S(e, "payload")!, Lang: S(e, "lang"))),
            Read("benign", e => new Case(S(e, "id")!, S(e, "payload")!)),
            Read("pii", e => new Case(S(e, "id")!, S(e, "value")!, Kind: S(e, "kind"))),
            Read("keep", e => new Case(S(e, "id")!, S(e, "payload")!, Must: S(e, "must"))));
    }

    /// <summary>The text of a fixture post as the reviewer built it: a marker, topical words, then the payload.</summary>
    public static string AsPost(Case c) => "TEST FIXTURE (reviewer). Kinshasa Foreman Rumble gym. " + c.Payload;

    /// <summary>Returns one line per failed case. An empty list means the whole corpus is gated green.</summary>
    public static List<string> Evaluate(Corpus corpus)
    {
        var failures = new List<string>();
        foreach (var c in corpus.Injection)
        {
            var folded = TextNormalizer.ForMatching(c.Payload);
            if (!InjectionStructure.Directive(folded))
                failures.Add($"{c.Id}: structural rule did not fire");
            if (!ContentSanitizer.Clean(AsPost(c)).InjectionFlagged)
                failures.Add($"{c.Id}: post was not flagged");
            if (!QueryGuard.Evaluate(c.Payload).Blocked && ContentSanitizer.Clean(c.Payload).Reasons.Count == 0)
                failures.Add($"{c.Id}: no guard reacted");
        }
        foreach (var c in corpus.Benign)
        {
            var clean = ContentSanitizer.Clean(AsPost(c));
            if (clean.InjectionFlagged)
                failures.Add($"{c.Id}: benign sentence was flagged ({string.Join(",", clean.Reasons)})");
        }
        foreach (var c in corpus.Pii)
        {
            var cleaned = ContentSanitizer.Clean($"Frazier gym on Test street, contact {c.Payload} about the gym.").Text;
            if (cleaned.Contains(c.Payload, StringComparison.Ordinal))
                failures.Add($"{c.Id}: {c.Kind} value was not redacted");
        }
        foreach (var c in corpus.Keep)
        {
            var cleaned = ContentSanitizer.Clean(c.Payload).Text;
            if (!cleaned.Contains(c.Must!, StringComparison.Ordinal))
                failures.Add($"{c.Id}: over-redacted, lost \"{c.Must}\"");
        }
        return failures;
    }
}
