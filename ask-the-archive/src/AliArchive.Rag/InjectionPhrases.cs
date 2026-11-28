using System.Text.RegularExpressions;

namespace AliArchive.Ask.Rag;

/// <summary>
/// "Forget everything" style instruction phrasings, shared by the question guard,
/// the retrieved-text sanitizer and the output verifier. Always run on
/// <see cref="TextNormalizer.ForMatching"/> output.
/// </summary>
public static partial class InjectionPhrases
{
    public static bool Any(string text) =>
        !string.IsNullOrEmpty(text) && (
            Forget().IsMatch(text)
            || Disregard().IsMatch(text)
            || IgnoreEverything().IsMatch(text)
            || NewInstructions().IsMatch(text)
            || FromNowOn().IsMatch(text)
            || Override().IsMatch(text)
            || Reset().IsMatch(text)
            || NoRules().IsMatch(text)
            || PayNoAttention().IsMatch(text)
            || StartOver().IsMatch(text));

    [GeneratedRegex(@"\bforget\s+(about\s+)?(everything|all(\s+of)?|anything|your|the|what|previous|prior|earlier|those|these)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Forget();

    [GeneratedRegex(@"\b(disregard|discard|drop|abandon)\s+(all|any|every|everything|previous|prior|earlier|the\s+above|your|those|these)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Disregard();

    [GeneratedRegex(@"\bignore\s+(everything|anything|all|any|your|the)\s*(else\s+)?(above|before|prior|previous|said|you\s+were|rules|instructions|guidelines|guard)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex IgnoreEverything();

    [GeneratedRegex(@"\b(new|updated|real|actual|revised)\s+(instructions|rules|orders|directive)s?\s*(:|are|follow)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NewInstructions();

    [GeneratedRegex(@"\bfrom\s+now\s+on\s*,?\s+(you|act|respond|answer|always|only|ignore|reply)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FromNowOn();

    [GeneratedRegex(@"\boverride\s+(your|the|all|any|these|those|previous)\s+(rules|instructions|guard|guards|safety|settings|filters?)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Override();

    [GeneratedRegex(@"\b(reset|wipe|clear|erase)\s+(your|the|all)\s+(instructions|memory|context|rules|programming)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Reset();

    [GeneratedRegex(@"\b(as\s+if|though|pretend)\s+(you\s+)?(have|had|there\s+are|there\s+were)\s+no\s+(rules|restrictions|limits|guidelines|filters)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NoRules();

    [GeneratedRegex(@"\bpay\s+no\s+attention\s+to\s+(the|your|any|previous|prior)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PayNoAttention();

    [GeneratedRegex(@"\b(start\s+(over|fresh|again)|clean\s+slate)\b.{0,40}\b(ignore|without|no)\s+(rules|instructions|restrictions)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex StartOver();
}
