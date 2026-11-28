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

        string quote;
        if (PersonalDataMarker().IsMatch(best.SanitizedText))
        {
            // A sentence that had personal data removed is never quoted: a redacted quote would not be
            // verbatim, and the remaining words may still point at the person. Quote a clean sentence or nothing.
            quote = BestSentence(question, best.SanitizedText, skipRedacted: true) ?? "";
        }
        else
        {
            quote = best.SanitizedText.Length <= 650
                ? best.SanitizedText
                : BestSentence(question, best.SanitizedText, skipRedacted: false) ?? best.SanitizedText;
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

    [GeneratedRegex(@"\[redacted-(?:email|phone|ip|name)\]", RegexOptions.CultureInvariant)]
    private static partial Regex PersonalDataMarker();

    [GeneratedRegex(@"(?<=\.)\s+", RegexOptions.CultureInvariant)]
    private static partial Regex SentenceSplit();
}
