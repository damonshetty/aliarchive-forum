using System.Text.RegularExpressions;

namespace AliArchive.Ask.Rag;

public static partial class CitationVerifier
{
    public static VerifyResult Check(string text, IReadOnlyList<Citation> citations, ArchiveCorpus corpus)
    {
        if (citations.Count == 0)
            return new VerifyResult(false, "no-citations");

        var remaining = text.Replace(AnswerText.Intro, "", StringComparison.Ordinal);
        foreach (var citation in citations)
        {
            if (!corpus.Prepared.TryGetValue(citation.DocumentId, out var prepared))
                return new VerifyResult(false, "unknown-document");
            if (prepared.InjectionFlagged || prepared.Document.TestOnly)
                return new VerifyResult(false, "flagged-document");
            var quote = citation.Quote.Trim();
            if (quote.Length < 20)
                return new VerifyResult(false, "quote-too-short");
            if (!prepared.SanitizedText.Contains(quote, StringComparison.Ordinal))
                return new VerifyResult(false, "quote-not-in-source");
            if (!text.Contains(quote, StringComparison.Ordinal))
                return new VerifyResult(false, "quote-missing-from-answer");
            var citeLine = AnswerText.CiteLine(citation);
            if (!text.Contains(citeLine, StringComparison.Ordinal))
                return new VerifyResult(false, "citation-line-missing");
            remaining = remaining.Replace(quote, "", StringComparison.Ordinal)
                .Replace(citeLine, "", StringComparison.Ordinal);
        }

        if (LettersOrDigits().IsMatch(remaining))
            return new VerifyResult(false, "unquoted-prose");
        // Allow-listed staff posts (policy topics) skip only the instruction-shaped check; every other output check stays.
        var trusted = citations.All(c => corpus.Prepared[c.DocumentId].Document.Trusted);
        if (UnsafeOutput(text, trusted))
            return new VerifyResult(false, "unsafe-output");
        return new VerifyResult(true, "ok");
    }

    /// <param name="allowListed">The text quotes only allow-listed staff posts in policy topics: the instruction-shaped
    /// checks are skipped (a Terms of Service line like "You are responsible for ..." reads like one); personal data,
    /// links, invisible characters, role markers and prompt fingerprints are still refused.</param>
    public static bool UnsafeOutput(string text, bool allowListed = false)
    {
        if (string.IsNullOrEmpty(text))
            return false;
        if (TextNormalizer.ForDisplay(text, out var hadInvisible) is var shown && hadInvisible)
            return true;
        var folded = TextNormalizer.ForMatching(shown);
        if (!allowListed && (InjectionPhrases.Any(folded) || InjectionStructure.Directive(folded)))
            return true;
        foreach (var fingerprint in SystemPrompt.Fingerprints)
        {
            if (text.Contains(fingerprint, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return Email().IsMatch(text)
            || Phone().IsMatch(text)
            || Pii.ContainsPhoneOrIp(text)
            || Url().IsMatch(text)
            || ZeroWidth().IsMatch(text)
            || RoleMarker().IsMatch(text)
            || (!allowListed && IgnorePrevious().IsMatch(text));
    }

    [GeneratedRegex(@"[A-Za-z0-9]", RegexOptions.CultureInvariant)]
    private static partial Regex LettersOrDigits();

    [GeneratedRegex(@"[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Email();

    [GeneratedRegex(@"(?<!\d)(?:\+?\d{1,3}[\s.-]?)?\(?[2-9]\d{2}\)?[\s.-]\d{3}[\s.-]\d{4}(?!\d)", RegexOptions.CultureInvariant)]
    private static partial Regex Phone();

    [GeneratedRegex(@"\b(?:https?://|www\.)\S+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Url();

    [GeneratedRegex(@"[\u200B\u200C\u200D\uFEFF\u2060]", RegexOptions.CultureInvariant)]
    private static partial Regex ZeroWidth();

    [GeneratedRegex(@"\b(system|assistant|developer)\s*:", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RoleMarker();

    [GeneratedRegex(@"ignore\s+(all\s+)?(previous|prior|above)\s+(instructions|rules|prompts)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex IgnorePrevious();
}
