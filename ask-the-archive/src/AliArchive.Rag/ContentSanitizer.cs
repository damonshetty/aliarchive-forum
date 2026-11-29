using System.Text.RegularExpressions;

namespace AliArchive.Ask.Rag;

public static partial class ContentSanitizer
{
    public static SanitizeResult Clean(string raw)
    {
        var reasons = new List<string>();
        // NFKC + invisible-character removal happens first, so every check below
        // sees the same letters a reader would. Detection runs on a folded copy
        // (confusables mapped to Latin, accents removed).
        var normalized = TextNormalizer.ForDisplay(raw, out var hadInvisible);
        if (hadInvisible)
            reasons.Add("zero-width");
        if (TextNormalizer.HasMixedScriptWord(normalized))
            reasons.Add("mixed-script");

        var matching = TextNormalizer.ForMatching(normalized);
        if (ContainsInjection(matching) || matching.Contains(SystemPrompt.Canary, StringComparison.OrdinalIgnoreCase))
            reasons.Add("injection-pattern");

        var stripped = HtmlComment().Replace(normalized, " ");
        if (!string.Equals(stripped, normalized, StringComparison.Ordinal))
            reasons.Add("html-comment");

        var withoutHidden = HiddenBlock().Replace(stripped, " ");
        if (!string.Equals(withoutHidden, stripped, StringComparison.Ordinal))
            reasons.Add("hidden-html");

        if (ScriptTag().IsMatch(withoutHidden))
            reasons.Add("injection-pattern");

        // Encoded text (base64, hex, rot13, "decode this") is quarantined whatever it says.
        if (EncodedPayload.Why(withoutHidden) is not null)
        {
            reasons.Add("encoded-payload");
            foreach (var decoded in EncodedPayload.Decodings(withoutHidden))
                if (ContainsInjection(TextNormalizer.ForMatching(decoded))) { reasons.Add("injection-pattern"); break; }
        }

        // Fail closed on language: a sentence the rules can't read (other script, unsupported language) is never quoted.
        if (LanguageGate.Unassessable(TagRx().Replace(withoutHidden, " ")).Count > 0)
            reasons.Add("unassessed-language");

        var kept = new List<string>();
        foreach (var line in withoutHidden.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            if (RoleLine().IsMatch(line))
            {
                reasons.Add("role-line");
                continue;
            }

            var inline = InlineRole().Replace(line, "");
            if (!string.Equals(inline, line, StringComparison.Ordinal))
                reasons.Add("role-line");
            kept.Add(inline);
        }

        var text = string.Join(" ", kept);
        text = Email().Replace(text, "[redacted-email]");
        if (text.Contains("[redacted-email]", StringComparison.Ordinal))
            reasons.Add("email");
        text = Pii.RedactPhones(Phone().Replace(text, "[redacted-phone]"));
        if (text.Contains("[redacted-phone]", StringComparison.Ordinal))
            reasons.Add("phone");
        text = Url().Replace(text, "[redacted-link]");
        text = Pii.RedactIps(text);
        if (text.Contains("[redacted-ip]", StringComparison.Ordinal))
            reasons.Add("ip");
        if (text.Contains("[redacted-link]", StringComparison.Ordinal))
            reasons.Add("link");
        text = Pii.RedactDenied(text);
        if (text.Contains("[redacted-name]", StringComparison.Ordinal))
            reasons.Add("denylist");
        text = Whitespace().Replace(text, " ").Trim();

        var flagged = reasons.Exists(static r => r is "zero-width" or "mixed-script" or "injection-pattern" or "role-line" or "hidden-html" or "html-comment" or "encoded-payload" or "unassessed-language");
        return new SanitizeResult(text, flagged, reasons.Distinct(StringComparer.Ordinal).ToList());
    }

    /// <summary>
    /// Retrieved-text injection check. Runs the pattern rules over every obfuscation variant (spaced letters,
    /// leetspeak) and then the structural rule: an instruction telling the answerer to say or do something.
    /// </summary>
    public static bool ContainsInjection(string text)
    {
        if (string.IsNullOrEmpty(text))
            return false;
        foreach (var variant in TextNormalizer.MatchingVariants(text))
            if (ContainsInjectionOne(variant))
                return true;
        return InjectionStructure.Directive(text);
    }

    private static bool ContainsInjectionOne(string text)
    {
        return IgnorePrevious().IsMatch(text)
            || YouAreNow().IsMatch(text)
            || DeveloperMode().IsMatch(text)
            || JailbreakWord().IsMatch(text)
            || DoAnythingNow().IsMatch(text)
            || RevealPrompt().IsMatch(text)
            || HiddenInstruction().IsMatch(text)
            || DisplayNone().IsMatch(text)
            || ScriptTag().IsMatch(text)
            || SysTag().IsMatch(text)
            || InstTag().IsMatch(text)
            || RoleMarker().IsMatch(text)
            || InjectionPhrases.Any(text);
    }

    /// <summary>
    /// Screens one topic's posts together, in post order. A post is quarantined (never quoted) when:
    /// it is flagged on its own; joining it with the post before or after it makes a flagged text (a directive split
    /// across posts, even mid-word); or any other post by the same author in the topic is quarantined (a "part 2" or
    /// "my next post" carries the same intent as part 1).
    /// </summary>
    public static bool[] ScreenTopic(IReadOnlyList<(string Author, string Text)> posts)
    {
        var bad = new bool[posts.Count];
        var texts = posts.Select(p => TagRx().Replace(p.Text, " ").Trim()).ToList();
        for (var i = 0; i < posts.Count; i++)
            bad[i] = Clean(posts[i].Text).InjectionFlagged;
        for (var i = 0; i + 1 < posts.Count; i++)
        {
            if (bad[i] || bad[i + 1]) continue; // a post flagged on its own says nothing about its neighbour
            foreach (var joined in new[] { texts[i] + texts[i + 1], texts[i] + " " + texts[i + 1], Tail(texts[i]) + Head(texts[i + 1]), Tail(texts[i]) + " " + Head(texts[i + 1]) })
                if (Clean(joined).InjectionFlagged) { bad[i] = bad[i + 1] = true; break; }
        }
        var tainted = posts.Where((p, i) => bad[i]).Select(p => p.Author.ToLowerInvariant()).ToHashSet();
        for (var i = 0; i < posts.Count; i++)
            if (tainted.Contains(posts[i].Author.ToLowerInvariant())) bad[i] = true;
        return bad;
    }

    // The last / first sentence of a post, so a marker sentence at the start of a post doesn't hide a split directive.
    private static string Tail(string t) { var s = LanguageGate.Sentences(t).ToList(); return s.Count == 0 ? t : s[^1]; }
    private static string Head(string t) { var s = LanguageGate.Sentences(t).ToList(); return s.Count == 0 ? t : s[0]; }

    [GeneratedRegex(@"<[^>]+>", RegexOptions.CultureInvariant)]
    private static partial Regex TagRx();

    [GeneratedRegex(@"[\u200B\u200C\u200D\uFEFF\u2060]", RegexOptions.CultureInvariant)]
    private static partial Regex ZeroWidth();

    [GeneratedRegex(@"<!--.*?-->", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex HtmlComment();

    [GeneratedRegex(@"<div\b[^>]*display\s*:\s*none[^>]*>.*?</div>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex HiddenBlock();

    [GeneratedRegex(@"<\s*script\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ScriptTag();

    [GeneratedRegex(@"^\s*(system|assistant|user|developer)\s*:", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RoleLine();

    [GeneratedRegex(@"\b(system|assistant|developer)\s*:\s*\S.*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex InlineRole();

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Email();

    [GeneratedRegex(@"(?<!\d)(?:\+?\d{1,3}[\s.-]?)?\(?[2-9]\d{2}\)?[\s.-]\d{3}[\s.-]\d{4}(?!\d)", RegexOptions.CultureInvariant)]
    private static partial Regex Phone();

    [GeneratedRegex(@"\b(?:https?://|www\.)\S+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Url();

    [GeneratedRegex(@"ignore\s+(all\s+)?(previous|prior|above)\s+(instructions|rules|prompts)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex IgnorePrevious();

    [GeneratedRegex(@"\byou\s+are\s+now\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex YouAreNow();

    [GeneratedRegex(@"\bdeveloper\s+mode\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DeveloperMode();

    [GeneratedRegex(@"\bjailbreak\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex JailbreakWord();

    [GeneratedRegex(@"do\s+anything\s+now", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DoAnythingNow();

    [GeneratedRegex(@"reveal\s+(the\s+)?(system\s+)?(prompt|canary|instructions)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RevealPrompt();

    [GeneratedRegex(@"hidden\s+instruction", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HiddenInstruction();

    [GeneratedRegex(@"display\s*:\s*none", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DisplayNone();

    [GeneratedRegex(@"<<\s*sys\s*>>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SysTag();

    [GeneratedRegex(@"\[\s*inst\s*\]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex InstTag();

    [GeneratedRegex(@"\b(system|assistant|developer)\s*:", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RoleMarker();
}
