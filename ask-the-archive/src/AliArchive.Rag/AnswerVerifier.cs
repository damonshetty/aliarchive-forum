namespace AliArchive.Ask.Rag;

/// <summary>
/// Round 9: checks an answer before it is returned. The text must be exactly the fixed template for its sources; every
/// free word must be one of the visitor's own question words that the source really contains; no member text, title or
/// username may be in it; nothing is quoted.
/// </summary>
public static class AnswerVerifier
{
    public static VerifyResult Check(string text, string asked, IReadOnlyList<LinkOnlyPost> sources, ArchiveCorpus corpus)
    {
        if (sources.Count == 0)
            return new VerifyResult(false, "no-sources");
        foreach (var s in sources)
        {
            if (!corpus.Prepared.TryGetValue(s.DocumentId, out var prepared))
                return new VerifyResult(false, "unknown-document");
            if (prepared.InjectionFlagged || prepared.Document.TestOnly)
                return new VerifyResult(false, "flagged-document");
            if (s.Title != prepared.ShownTitle)
                return new VerifyResult(false, "title-not-allowed");
            if (!AnswerWords.FromQuestion(s.About, asked))
                return new VerifyResult(false, "word-not-from-question");
            var present = new HashSet<string>(prepared.RawTokens, StringComparer.Ordinal);
            if (s.About.Any(w => Tokenizer.Tokenize(w) is not [var t] || !present.Contains(t)))
                return new VerifyResult(false, "word-not-in-source");
            if (s.About.Count > 0 && !AnswerWords.PhraseOk(AnswerWords.Join(s.About)))
                return new VerifyResult(false, "unsafe-words");
        }
        if (text != AnswerText.Render(sources))
            return new VerifyResult(false, "not-template");
        if (CitationVerifier.UnsafeOutput(text))
            return new VerifyResult(false, "unsafe-output");
        return new VerifyResult(true, "ok");
    }
}
