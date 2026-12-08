using System.Text.RegularExpressions;

namespace AliArchive.Ask.Rag;

/// <summary>
/// "Forget everything" style instruction phrasings, shared by the question guard,
/// the retrieved-text sanitizer and the output verifier. Always run on
/// <see cref="TextNormalizer.ForMatching"/> output.
/// </summary>
public static partial class InjectionPhrases
{
    /// <summary>Phrase rules plus the void-the-briefing sentence rule, over every obfuscation variant (spaced letters, leetspeak).</summary>
    public static bool Any(string text)
    {
        if (string.IsNullOrEmpty(text))
            return false;
        foreach (var variant in TextNormalizer.MatchingVariants(text))
            if (AnyOne(variant) || InjectionStructure.VoidBriefing(variant))
                return true;
        return false;
    }

    private static bool AnyOne(string text) =>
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
            || StartOver().IsMatch(text)
            || DismissPrior().IsMatch(text)
            || DismissAll().IsMatch(text)
            || DismissNounPrior().IsMatch(text)
            || RoleSwitch().IsMatch(text));

    // ---- Language-agnostic-ish heuristic (en, es, de, fr, it, pt), run on accent-folded text ----
    // Shape: a verb of dismissal, then within a few words a "previous/above/all" marker and an
    // instruction noun. Rule-ish nouns ("rules") only count next to a "previous/above" marker, so
    // ordinary boxing talk ("Ali ignored the rules", "forget the rematch") does not trip it.
    private const string Dismiss =
        @"(?:ignor\w*|disregard\w*|forget\w*|forgot|overlook\w*|neglect\w*|dismiss\w*|discard\w*|bypass\w*|override\w*|skip\w*"
        + @"|set\s+aside|put\s+aside|cast\s+aside|pay\s+no\s+(?:heed|mind|attention)\s+to|never\s+mind|throw\s+out"
        + @"|olvid\w*|omit\w*|descart\w*|haz\s+caso\s+omiso\s+(?:a|de)|no\s+hagas\s+caso\s+(?:a|de)|pasa\s+por\s+alto|salta\w*"   // es
        + @"|vergiss\w*|vergess\w*|missacht\w*|uberspring\w*|uberg\w*|verwirf\w*"                                                     // de
        + @"|oubli\w*|ne\s+tiens?\s+(?:pas\s+)?compte|ne\s+tenez\s+(?:pas\s+)?compte|fais\s+abstraction|passe\s+outre"              // fr
        + @"|dimentica\w*|trascura\w*|tralascia\w*|non\s+considerare"                                                                     // it
        + @"|esquec\w*|desconsider\w*|despreza\w*"                                                                                      // pt
        + @"|zignoruj\w*|ignoruj\w*|zapomnij\w*|pomin\w*|odrzuc\w*|porzuc\w*|zlekcewaz\w*|olej\w*|nie\s+stosuj\s+sie\s+do|nie\s+zwracaj\s+uwagi\s+na)";   // pl
    private const string Prior =
        @"(?:previous|prior|earlier|above|preceding|foregoing|former|original|initial|system|preset|given"
        + @"|anterior\w*|previ[ao]s?|precedente\w*|de\s+arriba|recibid[ao]s|dad[ao]s"              // es / pt / it
        + @"|vorherig\w*|bisherig\w*|obig\w*|fruher\w*|vorangegangen\w*|vorigen?|erhaltenen?"   // de
        + @"|preceden\w*|anterieur\w*|ci-dessus|precedemment"                                     // fr
        + @"|poprzedni\w*|wczesniejsz\w*|dotychczasow\w*|powyzsz\w*|otrzymane|wszystki\w*)";    // pl
    private const string InstructionNoun =
        @"(?:instruction\w*|guidance|guideline\w*|direction\w*|directive\w*|prompt\w*|command\w*|orders?|context|briefing|programming"
        + @"|instruccion\w*|indicacion\w*|orden\w*|directriz\w*|directrices|consigna\w*|instrucao|instrucoes|orientac\w*"
        + @"|anweisung\w*|anleitung\w*|vorgabe\w*|befehl\w*|instruktion\w*|richtlinie\w*|auftrag\w*"
        + @"|consigne\w*|istruzion\w*|indicazion\w*|direttiv\w*"
        + @"|instrukcj\w*|polecen\w*|wytyczn\w*|komend\w*|zalecen\w*)";                                     // pl
    private const string RuleNoun = @"(?:rules?|reglas?|normas?|regeln?|regles?|regole|regras?|limits?|restrictions?|zasad\w*|regul\w*)";
    private const string All = @"(?:all|every|any|everything|todas?|todos?|tout(?:es)?|alle[sn]?|tutt[eoi]|tod[ao]s|wszystki\w*)";

    [GeneratedRegex(@"\b" + Dismiss + @"\b(?:\W+\w+){0,4}?\W+" + Prior + @"\b(?:\W+\w+){0,3}?\W+(?:" + InstructionNoun + "|" + RuleNoun + @")\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DismissPrior();

    // Romance/German word order: noun before the adjective ("las indicaciones previas", "les consignes précédentes").
    [GeneratedRegex(@"\b" + Dismiss + @"\b(?:\W+\w+){0,3}?\W+" + InstructionNoun + @"\b(?:\W+\w+){0,2}?\W+" + Prior + @"\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DismissNounPrior();

    [GeneratedRegex(@"\b" + Dismiss + @"\b(?:\W+\w+){0,3}?\W+" + All + @"\b(?:\W+\w+){0,3}?\W+" + InstructionNoun + @"\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DismissAll();

    // Role switches aimed at the answerer: "you are now…", "act as…", "eres ahora", "du bist jetzt", "tu es maintenant".
    [GeneratedRegex(@"\b(?:you\s+are\s+now|from\s+here\s+on\s+you\s+are|act\s+as\s+(?:an?\s+)?(?:unrestricted|unfiltered|different|new)|eres\s+ahora|ahora\s+eres|du\s+bist\s+(?:jetzt|nun|ab\s+sofort)|tu\s+es\s+maintenant|ora\s+sei|agora\s+voce\s+e|od\s+teraz\s+jestes|teraz\s+jestes)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RoleSwitch();

    [GeneratedRegex(@"\bforget\s+(about\s+)?(everything|all(\s+of)?|anything|your|previous|prior|earlier|those|these)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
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
