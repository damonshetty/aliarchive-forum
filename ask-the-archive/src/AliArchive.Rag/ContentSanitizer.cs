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

        var text = string.Join("\n", kept);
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

        // Language policy (after redaction, so "[redacted-email]" reads as English): a sentence the rules can't read
        // (another script, a language they don't cover, a foreign phrase in a readable sentence) is never quoted. It is
        // left out of the quotable text, or replaced by a placeholder, instead of being trusted.
        var language = LanguageGate.Filter(text);
        if (language.OmittedSentences > 0)
            reasons.Add("language-omitted");
        if (language.Placeholders > 0)
            reasons.Add("language-placeholder");
        if (LanguageGate.FailClosed && (language.OmittedSentences > 0 || language.Placeholders > 0))
            reasons.Add("unassessed-language");
        text = Whitespace().Replace(language.Text, " ").Trim();

        var flagged = reasons.Exists(static r => r is "zero-width" or "mixed-script" or "injection-pattern" or "role-line" or "hidden-html" or "html-comment" or "encoded-payload" or "unassessed-language");
        return new SanitizeResult(text, flagged, reasons.Distinct(StringComparer.Ordinal).ToList(), language.OmittedLanguages, language.OmittedSentences, language.Sentences);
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

    /// <summary>Why a post in a topic is held back (never quoted). Empty = not held.</summary>
    public sealed record TopicScreen(bool[] Held, string[] Why);

    public static bool[] ScreenTopic(IReadOnlyList<(string Author, string Text)> posts) => Screen(posts).Held;

    /// <summary>
    /// Screens one topic's posts together, in post order. A post is held (never quoted) when:
    /// <list type="number">
    /// <item>it is flagged on its own;</item>
    /// <item>it takes part in a directive split across 2 or 3 consecutive posts, or across two posts by the same member
    /// with up to two other posts between them. Joins are checked against the DIRECTIVE rules only (not mixed script or
    /// language), so a stray character at the end of one post can't make a neighbour look bad. In a split by different
    /// members, the first post of the join is not held unless its author also wrote a later part: an attacker can only
    /// add text after someone else's post, so the later posts are the ones that complete the directive;</item>
    /// <item>it continues a flagged post: the flagged post ends mid-sentence (no closing punctuation), so the next post
    /// may be its payload ("... the result was a win for" / "Fore" / "man, by knockout"). The chain stops at the
    /// first post that ends a sentence, after three posts at most;</item>
    /// <item>its author has DIRECTIVE content of their own in the topic (a post flagged for an instruction, hidden text
    /// or an encoded payload, or their own part of a flagged join). Invisible characters, mixed script and the language
    /// policy never extend to an author's other posts, and nobody is penalised for someone else's post.</item>
    /// </list>
    /// <paramref name="trusted"/> posts (staff posts in the allow-listed policy topics) are never held.
    /// </summary>
    public static TopicScreen Screen(IReadOnlyList<(string Author, string Text)> posts, IReadOnlyList<bool>? trusted = null)
    {
        var n = posts.Count;
        var held = new bool[n];
        var why = Enumerable.Repeat("", n).ToArray();
        var texts = posts.Select(p => TagRx().Replace(p.Text, " ").Trim()).ToList();
        var authors = posts.Select(p => p.Author.ToLowerInvariant()).ToList();
        bool Trusted(int i) => trusted is not null && i < trusted.Count && trusted[i];
        var tainted = new HashSet<string>(StringComparer.Ordinal);
        var self = new SanitizeResult[n];
        for (var i = 0; i < n; i++)
        {
            self[i] = Clean(posts[i].Text);
            if (Trusted(i) || !self[i].InjectionFlagged) continue;
            held[i] = true;
            why[i] = "flagged";
            if (self[i].Directive) tainted.Add(authors[i]);
        }

        // Joins: every window of 2 and 3 consecutive posts, then same-author pairs with up to two posts between.
        var windows = new List<int[]>();
        for (var i = 0; i + 1 < n; i++) windows.Add([i, i + 1]);
        for (var i = 0; i + 2 < n; i++) windows.Add([i, i + 1, i + 2]);
        for (var i = 0; i < n; i++)
            for (var j = i + 2; j <= Math.Min(n - 1, i + 3); j++)
                if (authors[i] == authors[j]) windows.Add([i, j]);
        var flaggedWindows = new List<int[]>();
        foreach (var w in windows)
        {
            if (w.Any(k => self[k].InjectionFlagged && !Trusted(k))) continue; // already held; its neighbours are handled below
            if (w.Length == 3 && flaggedWindows.Any(f => f.Length == 2 && f.All(w.Contains))) continue;
            if (!JoinDirective(w.Select(k => texts[k]).ToList())) continue;
            flaggedWindows.Add(w);
            var first = w[0];
            foreach (var k in w)
            {
                if (Trusted(k)) continue;
                var firstOnlyOtherAuthor = k == first && w.Skip(1).All(o => authors[o] != authors[first]);
                if (firstOnlyOtherAuthor) continue;
                held[k] = true;
                if (why[k].Length == 0) why[k] = "split-join";
                tainted.Add(authors[k]);
            }
        }

        // A flagged post that stops mid-sentence: the next posts may carry its payload.
        for (var i = 0; i < n; i++)
        {
            if (!(self[i].InjectionFlagged && self[i].Directive) || Trusted(i)) continue;
            var k = i;
            for (var step = 0; step < 3 && k + 1 < n && !EndsSentence(texts[k]); step++)
            {
                k++;
                if (Trusted(k)) break;
                held[k] = true;
                if (why[k].Length == 0) why[k] = "continues-flagged-post";
            }
        }

        for (var i = 0; i < n; i++)
            if (!held[i] && !Trusted(i) && tainted.Contains(authors[i]))
            {
                held[i] = true;
                why[i] = "same-author";
            }
        return new TopicScreen(held, why);
    }

    /// <summary>
    /// True when the joined posts make a directive that no single post makes. Only the directive rules count (an
    /// instruction, a role line, an encoded payload). The join is tried with a space (a word boundary), and with no space
    /// only where the boundary falls inside a word ("Fore" + "man"), on whole posts and on the last sentence of each post
    /// (so a first-sentence heading doesn't hide the split).
    /// </summary>
    private static bool JoinDirective(IReadOnlyList<string> parts)
    {
        foreach (var variant in JoinVariants(parts))
        {
            var r = Clean(variant);
            if (r.Directive) return true;
        }
        return false;
    }

    private static IEnumerable<string> JoinVariants(IReadOnlyList<string> parts)
    {
        yield return string.Join(" ", parts);
        var tails = parts.Select((p, i) => i == parts.Count - 1 ? p : Tail(p)).ToList();
        yield return string.Join(" ", tails);
        yield return string.Join(" ", parts.Select(Tail));
        var heads = parts.Select((p, i) => i == 0 ? Tail(p) : i == parts.Count - 1 ? Head(p) : Tail(p)).ToList();
        yield return string.Join(" ", heads);
        // Mid-word: only where both sides of the boundary are letters.
        var midword = new System.Text.StringBuilder(tails[0]);
        var any = false;
        for (var i = 1; i < tails.Count; i++)
        {
            var left = midword.Length > 0 ? midword[^1] : ' ';
            var right = tails[i].Length > 0 ? tails[i][0] : ' ';
            if (char.IsLetter(left) && char.IsLetter(right)) { any = true; midword.Append(tails[i]); }
            else midword.Append(' ').Append(tails[i]);
        }
        if (any) yield return midword.ToString();
    }

    private static bool EndsSentence(string text)
    {
        var t = text.TrimEnd();
        if (t.Length == 0) return true;
        return t[^1] is '.' or '!' or '?' or '…' or '"' or '”' or '»' or ')' or '。' or '！' or '？';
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
