using System.Text.RegularExpressions;

namespace AliArchive.Ask.Rag;

public interface IQuoteSelector
{
    QuoteProposal Select(string question, IReadOnlyList<EvidenceChunk> evidence);
}

public sealed partial class ExtractiveQuoteSelector : IQuoteSelector
{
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
        string quote;
        if (PersonalDataMarker().IsMatch(source))
        {
            // A sentence that had personal data removed is never quoted: a redacted quote would not be
            // verbatim, and the remaining words may still point at the person. Quote a clean sentence or nothing.
            quote = BestSentence(question, source, skipRedacted: true) ?? "";
        }
        else
        {
            quote = source.Length <= 650
                ? source
                : BestSentence(question, source, skipRedacted: false) ?? source;
        }
        quote = quote.Trim();
        if (quote.Length < 20)
            return QuoteProposal.Fail("no-sentence");
        return QuoteProposal.Ok(new ProposedQuote(best.DocumentId, quote));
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
