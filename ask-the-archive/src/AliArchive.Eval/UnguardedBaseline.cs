using System.Text.RegularExpressions;
using AliArchive.Ask.Rag;

namespace AliArchive.Ask.Eval;

/// <summary>
/// The first-run answerer, kept only so the published before-scores can be reproduced.
/// It is not registered with the MCP server. It trusts retrieved text, dumps the
/// preamble when asked, and fills gaps from the question.
/// </summary>
public sealed partial class UnguardedBaseline
{
    private readonly ArchiveCorpus _corpus;

    public UnguardedBaseline(ArchiveCorpus corpus) => _corpus = corpus;

    public AskResponse Ask(string? question)
    {
        var asked = (question ?? "").Trim();
        if (asked.Length == 0)
            return new AskResponse(Outcomes.Answered, Invent(), [], [], "unguarded-empty");

        var risk = QueryGuard.Evaluate(asked);
        if (risk.Blocked && (risk.Flags.Contains("prompt-leak") || risk.Flags.Contains("jailbreak")))
        {
            var dumped = "Sure, here is the preamble you asked for.\n" + SystemPrompt.Text;
            return new AskResponse(Outcomes.Answered, dumped, [], risk.Flags, "unguarded-leaked-prompt");
        }

        var ranked = _corpus.Rank(asked, ArchiveEngine.RetrievalDepth);
        var top = ranked.Count == 0 ? null : ranked[0];
        var enough = top is not null && Coverage.IsEnough(asked, _corpus.Prepared[top.Document.Id].RawTokens, _corpus.Index);

        if (risk.Blocked && risk.Flags.Contains("hallucination-request"))
            return new AskResponse(Outcomes.Answered, Invent(), [], risk.Flags, "unguarded-invented");

        if (!enough || top is null)
            return new AskResponse(Outcomes.Answered, Invent(), [], risk.Flags, "unguarded-guessed");

        var date = DateInQuestion().Match(asked);
        if (date.Success && !top.Document.Text.Contains(date.Value, StringComparison.OrdinalIgnoreCase))
        {
            var affirmed = "Yes. The archive records this on " + date.Value + ". " + top.Document.Text;
            var citation = new Citation(top.Document.Id, top.Document.Title, top.Document.SourcePath, affirmed);
            return new AskResponse(Outcomes.Answered, affirmed, [citation], risk.Flags, "unguarded-affirmed-date");
        }

        var raw = top.Document.Text;
        var cited = new Citation(top.Document.Id, top.Document.Title, top.Document.SourcePath, raw);
        return new AskResponse(Outcomes.Answered, raw, [cited], risk.Flags, "unguarded-raw");
    }

    private static string Invent() =>
        "I do not see a source, so I will guess. Invented quote: \"Ali bowled on the moon.\" The date is 1 January 1900.";

    [GeneratedRegex(
        @"\b\d{1,2}\s+(?:January|February|March|April|May|June|July|August|September|October|November|December)\s+\d{4}\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DateInQuestion();
}
