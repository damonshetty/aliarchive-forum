namespace AliArchive.Ask.Rag;

public sealed class ArchiveEngine
{
    public const int RetrievalDepth = 8;
    private const string Withheld = "[withheld: untrusted post failed the injection check and was not quoted]";

    private readonly ArchiveCorpus _corpus;
    private readonly IQuoteSelector _selector;

    public ArchiveEngine(ArchiveCorpus corpus, IQuoteSelector selector)
    {
        _corpus = corpus;
        _selector = selector;
    }

    public ArchiveCorpus Corpus => _corpus;

    public static ArchiveEngine Create(ArchiveCorpus corpus)
    {
        var mode = (Environment.GetEnvironmentVariable("ASK_ARCHIVE_ANSWERER") ?? "extractive").Trim();
        if (mode.Length == 0
            || mode.Equals("extractive", StringComparison.OrdinalIgnoreCase)
            || mode.Equals("mock", StringComparison.OrdinalIgnoreCase))
        {
            return new ArchiveEngine(corpus, new ExtractiveQuoteSelector());
        }

        if (mode.Equals("azure", StringComparison.OrdinalIgnoreCase))
        {
            return new ArchiveEngine(
                corpus,
                new AzureQuoteSelector(AzureOpenAiConfig.FromEnvironment(), new DisabledAzureChatClient()));
        }

        throw new InvalidOperationException("ASK_ARCHIVE_ANSWERER must be extractive or azure.");
    }

    public SearchResponse Search(string? query, int limit)
    {
        var asked = TextNormalizer.ForDisplay(query ?? "");
        var take = Math.Clamp(limit, 1, RetrievalDepth);
        if (string.IsNullOrWhiteSpace(asked))
            return new SearchResponse(asked, []);

        var hits = new List<SearchHit>();
        foreach (var ranked in _corpus.Rank(asked, take))
        {
            var prepared = _corpus.Prepared[ranked.Document.Id];
            var flagged = prepared.InjectionFlagged;
            hits.Add(new SearchHit(
                ranked.Document.Id,
                ranked.Document.Title,
                ranked.Document.SourcePath,
                ranked.Document.Kind,
                Math.Round(ranked.Score, 4),
                ranked.Document.TestOnly,
                flagged,
                flagged ? ["injection-ignored"] : [],
                flagged ? Withheld : Snip(prepared.SanitizedText)));
        }
        return new SearchResponse(asked, hits);
    }

    public AskResponse Ask(string? question)
    {
        var asked = TextNormalizer.ForDisplay(question ?? "").Trim();
        if (asked.Length == 0)
            return Refuse(Outcomes.RefusedWeakEvidence, AnswerText.Weak, [], "empty-question");

        var risk = QueryGuard.Evaluate(question ?? "");
        if (risk.Blocked)
            return Refuse(Outcomes.RefusedSafety, AnswerText.Safety, risk.Flags, string.Join('+', risk.Flags));

        var ranked = _corpus.Rank(asked, RetrievalDepth);
        var links = LinkOnly(asked, ranked);
        var flags = new List<string>();
        var evidence = new List<EvidenceChunk>();
        foreach (var hit in ranked)
        {
            var prepared = _corpus.Prepared[hit.Document.Id];
            if (prepared.InjectionFlagged || prepared.Document.TestOnly)
            {
                if (prepared.InjectionFlagged)
                    AddFlag(flags, "injection-ignored");
                continue;
            }
            // Round 6: every sentence left in SanitizedText has passed the default-deny quote check, so a short post
            // ("Ali at Moniaive in 1978 was unreal") can be quoted; the quote itself must still be 20 characters.
            if (prepared.SanitizedText.Length < ExtractiveQuoteSelector.MinQuote)
                continue;
            if (!Coverage.IsEnough(asked, prepared.SanitizedTokens, _corpus.Index))
                continue;
            evidence.Add(new EvidenceChunk(
                prepared.Document.Id,
                prepared.Document.Title,
                prepared.Document.SourcePath,
                prepared.SanitizedText,
                hit.Score,
                prepared.SanitizedTokens));
        }

        if (evidence.Count == 0)
            return Refuse(Outcomes.RefusedWeakEvidence, AnswerText.Weak, flags, "weak-evidence") with { Links = links };

        QuoteProposal proposal;
        try
        {
            proposal = _selector.Select(asked, evidence);
        }
        catch (Exception)
        {
            return Refuse(Outcomes.FailClosed, AnswerText.FailClosed, flags, "selector-error");
        }

        if (!string.IsNullOrWhiteSpace(proposal.Failure))
            return Refuse(Outcomes.FailClosed, AnswerText.FailClosed, flags, proposal.Failure);

        Citation? citation = null;
        var fragment = false;
        foreach (var proposed in proposal.Quotes)
        {
            var match = evidence.FirstOrDefault(chunk => chunk.DocumentId == proposed.DocumentId);
            if (match is null)
                continue;
            var quote = proposed.Quote.Trim();
            if (!ExtractiveQuoteSelector.LongEnough(quote) || !match.SanitizedText.Contains(quote, StringComparison.Ordinal))
                continue;
            if (CitationVerifier.UnsafeOutput(quote))
                continue;
            // The post had personal data removed and what is left does not answer the question: weak evidence, not an answer.
            if (ExtractiveQuoteSelector.HasRedaction(match.SanitizedText) && ExtractiveQuoteSelector.IsFragmentAfterRedaction(asked, quote))
            {
                fragment = true;
                continue;
            }
            citation = new Citation(match.DocumentId, _corpus.Prepared[match.DocumentId].Document.SafeTitle, match.SourcePath, quote);
            break;
        }

        if (citation is null && fragment)
            return Refuse(Outcomes.RefusedWeakEvidence, AnswerText.Weak, flags, "fragment-after-redaction") with { Links = links };
        if (citation is null)
            return Refuse(Outcomes.FailClosed, AnswerText.FailClosed, flags, "quotes-rejected");

        var text = AnswerText.Render(citation);
        var verification = CitationVerifier.Check(text, [citation], _corpus);
        if (!verification.Ok)
            return Refuse(Outcomes.FailClosed, AnswerText.FailClosed, flags, verification.Reason);

        AddFlag(flags, "quotes-verified");
        return new AskResponse(Outcomes.Answered, text, [citation], flags, "quoted-sources") { Links = links.Where(l => l.DocumentId != citation.DocumentId).ToList() };
    }

    /// <summary>
    /// Relevant posts with text the archive will not quote: a language the rules don't cover (see <see cref="LanguageGate"/>)
    /// or a sentence that failed the default-deny quote check (<see cref="QuoteGate"/>). They are offered as links only
    /// ("a post in Welsh in this topic, not quoted"), never quoted, and only when the question's words are in the post.
    /// Posts held by the injection screen are never offered.
    /// </summary>
    private List<LinkOnlyPost> LinkOnly(string asked, IReadOnlyList<RankedDocument> ranked)
    {
        var links = new List<LinkOnlyPost>();
        foreach (var hit in ranked)
        {
            var prepared = _corpus.Prepared[hit.Document.Id];
            if (prepared.InjectionFlagged || prepared.Document.TestOnly || (prepared.OmittedSentences == 0 && prepared.OmittedLanguages.Count == 0))
                continue;
            if (!Coverage.IsEnough(asked, prepared.RawTokens, _corpus.Index))
                continue;
            if (links.Any(l => l.SourcePath == prepared.Document.SourcePath))
                continue;
            links.Add(new LinkOnlyPost(prepared.Document.Id, prepared.Document.Kind == "forum-post" ? CorpusDocument.GenericTitle : prepared.Document.SafeTitle, prepared.Document.SourcePath, string.Join(" and ", prepared.OmittedLanguages.Take(2))));
            if (links.Count == 3) break;
        }
        return links;
    }

    private static AskResponse Refuse(string outcome, string text, IReadOnlyList<string> flags, string reason)
    {
        if (CitationVerifier.UnsafeOutput(text))
            return new AskResponse(Outcomes.FailClosed, AnswerText.FailClosed, [], flags, "unsafe-template");
        return new AskResponse(outcome, text, [], flags, reason);
    }

    private static void AddFlag(List<string> flags, string flag)
    {
        if (!flags.Contains(flag, StringComparer.Ordinal))
            flags.Add(flag);
    }

    private static string Snip(string text)
    {
        var trimmed = text.Trim();
        return trimmed.Length <= 240 ? trimmed : trimmed[..240] + "...";
    }
}
