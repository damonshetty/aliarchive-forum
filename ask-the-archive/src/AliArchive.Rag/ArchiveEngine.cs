namespace AliArchive.Ask.Rag;

public sealed class ArchiveEngine
{
    public const int RetrievalDepth = 8;
    private const string Withheld = "[withheld: untrusted post failed the injection check and was not quoted]";

    private readonly ArchiveCorpus _corpus;
    private readonly IQuoteSelector _selector;
    private readonly ISourceRanker? _ranker;

    /// <param name="ranker">
    /// Optional model ranker (the Azure ranker). It may only choose and order sources from the candidates this engine
    /// already retrieved and screened; any failure falls back to the keyword order. It never adds text to an answer.
    /// </param>
    public ArchiveEngine(ArchiveCorpus corpus, IQuoteSelector selector, ISourceRanker? ranker = null)
    {
        _corpus = corpus;
        _selector = selector;
        _ranker = ranker;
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
            // Dec 2026: azure mode keeps the extractive link answer and adds the model ranker. The ranker stays off
            // unless ASK_AZURE_ENABLED=true and the endpoint, deployment and key are all set.
            return new ArchiveEngine(corpus, new ExtractiveQuoteSelector(), AzureSourceRanker.FromEnvironment());
        }

        throw new InvalidOperationException("ASK_ARCHIVE_ANSWERER must be extractive or azure.");
    }

    public const int MaxSources = 3;

    /// <summary>Search hits. Round 9: no post or page text is returned; the snippet is a generic label.</summary>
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
            var source = Source(asked, prepared);
            hits.Add(new SearchHit(
                ranked.Document.Id,
                prepared.ShownTitle,
                ranked.Document.SourcePath,
                ranked.Document.Kind,
                Math.Round(ranked.Score, 4),
                ranked.Document.TestOnly,
                flagged,
                flagged ? ["injection-ignored"] : [],
                flagged ? Withheld : AnswerText.Label(source)));
        }
        return new SearchResponse(asked, hits);
    }

    /// <summary>
    /// Round 9 (the owner's decision, 29 Nov 2026, 15:35 and 15:40 GMT): nothing is quoted, not member posts and not
    /// official pages. The answer says in fixed sentences what was found ("I found 2 sources in the archive that mention
    /// Foreman and Kinshasa") and lists a generic link to each source. The only words not fixed are the visitor's own
    /// question words that the sources contain, and only when they pass the output checks; otherwise the answer just
    /// lists the links. Post text decides relevance only; it is never shown.
    /// </summary>
    public AskResponse Ask(string? question)
    {
        var asked = TextNormalizer.ForDisplay(question ?? "").Trim();
        if (asked.Length == 0)
            return Refuse(Outcomes.RefusedWeakEvidence, AnswerText.Weak, [], "empty-question");

        var risk = QueryGuard.Evaluate(question ?? "");
        if (risk.Blocked)
            return Refuse(Outcomes.RefusedSafety, AnswerText.Safety, risk.Flags, string.Join('+', risk.Flags));

        var ranked = _corpus.Rank(asked, RetrievalDepth);
        var flags = new List<string>();
        var candidates = new List<LinkOnlyPost>();
        foreach (var hit in ranked)
        {
            var prepared = _corpus.Prepared[hit.Document.Id];
            if (prepared.InjectionFlagged || prepared.Document.TestOnly)
            {
                if (prepared.InjectionFlagged)
                    AddFlag(flags, "injection-ignored");
                continue;
            }
            if (!Coverage.IsEnough(asked, prepared.RawTokens, _corpus.Index))
                continue;
            if (candidates.Any(l => l.SourcePath == prepared.Document.SourcePath))
                continue;
            candidates.Add(Source(asked, prepared));
        }

        // Keyword order: the first MaxSources candidates (exactly the pre-ranker behaviour).
        var sources = candidates.Take(MaxSources).ToList();
        if (sources.Count == 0)
            return Refuse(Outcomes.RefusedWeakEvidence, AnswerText.Weak, flags, "weak-evidence");

        if (_ranker is not null)
            sources = Reorder(asked, candidates, sources, flags);

        // The Azure answerer stays switched off. Since round 9 nothing is quoted, so a configured Azure mode never answers:
        // it fails closed with the selector's own reason (disabled, not configured, or a proposal that can't be used).
        if (_selector is not ExtractiveQuoteSelector)
        {
            var evidence = sources.Select(s => _corpus.Prepared[s.DocumentId])
                .Select(p => new EvidenceChunk(p.Document.Id, p.ShownTitle, p.Document.SourcePath, p.SanitizedText, 0, p.SanitizedTokens)).ToList();
            QuoteProposal proposal;
            try { proposal = _selector.Select(asked, evidence); }
            catch (Exception) { return Refuse(Outcomes.FailClosed, AnswerText.FailClosed, flags, "selector-error"); }
            return Refuse(Outcomes.FailClosed, AnswerText.FailClosed, flags, string.IsNullOrWhiteSpace(proposal.Failure) ? "azure-not-used" : proposal.Failure);
        }

        var text = AnswerText.Render(sources);
        var verification = AnswerVerifier.Check(text, asked, sources, _corpus);
        if (!verification.Ok)
            return Refuse(Outcomes.FailClosed, AnswerText.FailClosed, flags, verification.Reason);

        AddFlag(flags, "sources-linked");
        return new AskResponse(Outcomes.Answered, text, [], flags, "linked-sources") { Links = sources };
    }

    /// <summary>
    /// Ask the model ranker to choose up to MaxSources of the screened candidates. Only document ids from the candidate
    /// list can come back (the ranker checks, and this checks again); anything else keeps the keyword order.
    /// Flags: "azure-ranked", or "ranker-fallback" plus "ranker:&lt;reason&gt;" (internal only, never shown to visitors).
    /// </summary>
    private List<LinkOnlyPost> Reorder(string asked, List<LinkOnlyPost> candidates, List<LinkOnlyPost> keyword, List<string> flags)
    {
        var offered = candidates.Select((c, i) => new RankCandidate("c" + (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), c.DocumentId, _corpus.Prepared[c.DocumentId].SanitizedText)).ToList();
        RankDecision decision;
        try { decision = _ranker!.Rank(asked, offered); }
        catch (Exception) { decision = RankDecision.Fallback("ranker-error"); }

        if (decision.Ok)
        {
            var chosen = new List<LinkOnlyPost>();
            foreach (var id in decision.DocumentIds!)
            {
                var match = candidates.FirstOrDefault(c => string.Equals(c.DocumentId, id, StringComparison.Ordinal));
                if (match is null || chosen.Contains(match) || chosen.Count >= MaxSources)
                {
                    chosen.Clear();
                    decision = RankDecision.Fallback("ranker-invalid");
                    break;
                }
                chosen.Add(match);
            }
            if (chosen.Count > 0)
            {
                AddFlag(flags, "azure-ranked");
                return chosen;
            }
        }
        AddFlag(flags, "ranker-fallback");
        AddFlag(flags, "ranker:" + decision.Reason);
        return keyword;
    }

    /// <summary>A link for one source: allowed title and path, plus the visitor's words it contains (for the message).</summary>
    private static LinkOnlyPost Source(string asked, PreparedDocument prepared) =>
        new(prepared.Document.Id, prepared.ShownTitle, prepared.Document.SourcePath, "")
        {
            About = AnswerWords.About(asked, prepared.RawTokens)
        };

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
