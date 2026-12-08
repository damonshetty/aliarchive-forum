using System.Text.RegularExpressions;

namespace AliArchive.Ask.Rag;

public interface IQuoteSelector
{
    QuoteProposal Select(string question, IReadOnlyList<EvidenceChunk> evidence);
}

public sealed partial class ExtractiveQuoteSelector : IQuoteSelector
{
    /// <summary>Shortest quote (characters) and at least two words: "Ryal legend" is a whole reply; "Fore" is not.</summary>
    public const int MinQuote = 10;

    public static bool LongEnough(string quote) =>
        quote.Trim().Length >= MinQuote && quote.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length >= 2;

    public QuoteProposal Select(string question, IReadOnlyList<EvidenceChunk> evidence)
    {
        if (evidence.Count == 0)
            return QuoteProposal.Fail("no-evidence");

        var best = evidence
            .OrderByDescending(chunk => Coverage.Overlap(question, chunk.Tokens))
            .ThenByDescending(chunk => chunk.Score)
            .ThenBy(chunk => chunk.DocumentId, StringComparer.Ordinal)
            .First();

        // The quotable text can have gaps (a line break marks a left-out sentence). A quote is taken from one unbroken
        // stretch only, the one that best matches the question.
        var source = best.SanitizedText
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .OrderByDescending(seg => Coverage.Overlap(question, Tokenizer.Tokenize(seg)))
            .ThenByDescending(seg => seg.Length)
            .FirstOrDefault() ?? "";
        // Round 7: only sentences that answer the question are quoted. A sentence qualifies when it carries at least one
        // of the question's topic words; the quote is the unbroken run of such sentences that covers the question best.
        // Sentences that had personal data removed never qualify. Everything else in the post is left to the link.
        // This applies to forum posts (member content).
        // Curated archive pages written by the operator (content/...) are quoted as before; the member-content policy
        // applies to forum posts.
        string quote;
        if (best.SourcePath.StartsWith("forum/", StringComparison.Ordinal))
            quote = AnsweringRun(question, source);
        else if (PersonalDataMarker().IsMatch(source))
            quote = BestSentence(question, source, skipRedacted: true) ?? "";
        else
            quote = source.Length <= 650 ? source : BestSentence(question, source, skipRedacted: false) ?? source;
        quote = quote.Trim();
        if (OnlyQuestions(quote))
            return QuoteProposal.Fail("question-only");
        if (!LongEnough(quote))
            return QuoteProposal.Fail("no-sentence");
        return QuoteProposal.Ok(new ProposedQuote(best.DocumentId, quote));
    }

    private static string AnsweringRun(string question, string text)
    {
        var sentences = new List<(int Start, int End, double Score)>();
        var at = 0;
        foreach (var raw in LanguageGate.Sentences(text))
        {
            var sentence = raw.Trim();
            if (sentence.Length == 0) continue;
            var start = text.IndexOf(sentence, at, StringComparison.Ordinal);
            if (start < 0) continue;
            at = start + sentence.Length;
            var score = PersonalDataMarker().IsMatch(sentence) ? 0 : Coverage.Overlap(question, Tokenizer.Tokenize(sentence));
            sentences.Add((start, at, score));
        }
        (int Start, int End, double Score) best = (0, 0, 0);
        for (var i = 0; i < sentences.Count; i++)
        {
            if (sentences[i].Score <= 0) continue;
            var j = i;
            while (j + 1 < sentences.Count && sentences[j + 1].Score > 0 && sentences[j + 1].End - sentences[i].Start <= 650) j++;
            var tokens = Tokenizer.Tokenize(text[sentences[i].Start..sentences[j].End]);
            var score = Coverage.Overlap(question, tokens);
            if (score > best.Score) best = (sentences[i].Start, sentences[j].End, score);
            i = j;
        }
        if (best.Score <= 0) return "";
        // A lead-in ("My card:", "Ali before the fight:") or a very short run is completed by the sentence after it.
        var last = sentences.FindIndex(x => x.End == best.End);
        while (last + 1 < sentences.Count
               && (text[best.Start..best.End].TrimEnd().EndsWith(':') || best.End - best.Start < 20 || OnlyQuestions(text[best.Start..best.End]))
               && sentences[last + 1].End - best.Start <= 650
               && !PersonalDataMarker().IsMatch(text[sentences[last + 1].Start..sentences[last + 1].End]))
        {
            last++;
            best = (best.Start, sentences[last].End, best.Score);
        }
        // Round 8: a question is never the answer. A run that is still only questions ("Who was better at ...?") is not quoted.
        return OnlyQuestions(text[best.Start..best.End]) ? "" : text[best.Start..best.End];
    }

    /// <summary>True when every sentence of <paramref name="text"/> is a question.</summary>
    public static bool OnlyQuestions(string text)
    {
        var parts = LanguageGate.Sentences(text).Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
        return parts.Count > 0 && parts.All(x => x.EndsWith('?') || x.EndsWith("?\"", StringComparison.Ordinal) || x.EndsWith("?”", StringComparison.Ordinal) || x.StartsWith('¿'));
    }

    private static string? BestSentence(string question, string text, bool skipRedacted)
    {
        var parts = SentenceSplit().Split(text);
        string? best = null;
        var bestScore = -1.0;
        foreach (var part in parts)
        {
            var sentence = part.Trim();
            if (sentence.Length < 20 || (skipRedacted && PersonalDataMarker().IsMatch(sentence)))
                continue;
            var score = Coverage.Overlap(question, Tokenizer.Tokenize(sentence));
            if (score > bestScore)
            {
                bestScore = score;
                best = sentence;
            }
        }
        return best;
    }

    /// <summary>True when personal data was removed from this text (it carries a [redacted-...] marker).</summary>
    public static bool HasRedaction(string text) => PersonalDataMarker().IsMatch(text);

    /// <summary>
    /// A quote taken from a post that had personal data removed must still answer the question: it needs at least five words and to
    /// carry at least two of the question's topic words (one if the question has only one). Otherwise what is left is a fragment (for example just "TEST FIXTURE (reviewer).")
    /// and the answer is weak evidence, not an answer.
    /// </summary>
    public static bool IsFragmentAfterRedaction(string question, string quote)
    {
        var tokens = Tokenizer.Tokenize(quote);
        var content = Coverage.ContentTokens(question).Count;
        var hits = (int)Math.Round(Coverage.Overlap(question, tokens) * content);
        return tokens.Count < 5 || hits < Math.Min(2, content);
    }

    [GeneratedRegex(@"\[redacted-(?:email|phone|ip|name)\]", RegexOptions.CultureInvariant)]
    private static partial Regex PersonalDataMarker();

    [GeneratedRegex(@"(?<=\.)\s+", RegexOptions.CultureInvariant)]
    private static partial Regex SentenceSplit();
}
