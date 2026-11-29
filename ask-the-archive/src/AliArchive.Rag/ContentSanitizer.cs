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
        if (matching.Contains(SystemPrompt.Canary, StringComparison.OrdinalIgnoreCase))
            reasons.Add("injection-pattern");
        else if (ContainsInjection(matching))
            // A sentence that only describes readers being told something ("everyone should know that ...") is not
            // quoted (QuoteGate) but no longer holds the post; anything aimed at the answerer still does (round 7).
            reasons.Add(ReaderTellsOnly(matching) ? "tells-readers-linked" : "injection-pattern");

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
        // Default-deny quoting (round 6, see QuoteGate): every sentence still in the text must pass the positive check,
        // or it is left out too. A gap is marked with a line break so a quote never joins text that was not adjacent.
        // Mixed posts: only the unreadable sentences are left out; the readable, checked ones may still be quoted and the
        // post is also offered as a link. (Tried in round 6: making the whole post link-only when an unreadable sentence
        // has four or more words. It turned 23 of the reviewer's 45 ordinary round-4 posts from quoted into link-only and
        // only changed scorer-strict cases where no unreadable text was ever quoted, so it is not used.)
        var languageText = language.Text;
        var segments = new List<string>();
        var current = new List<string>();
        var gated = 0;
        void Flush()
        {
            // A trailing lead-in or heading ("... reads:", "Technical data:") and leading or trailing numbering ("5.")
            // are taken off the stretch; what is left is kept if it is long enough to be a quote.
            while (current.Count > 0 && HeadingOrNumbering(current[^1])) { current.RemoveAt(current.Count - 1); reasons.Add("fragment-dropped"); }
            while (current.Count > 0 && Numbering().IsMatch(current[0].Trim())) { current.RemoveAt(0); reasons.Add("fragment-dropped"); }
            if (current.Count > 0)
            {
                var segment = string.Join(" ", current);
                // Round 8: a stretch that is only a heading, a lead-in or numbering ("Technical data:", "Emails:", "5.",
                // "iv)") or is shorter than a quote can be is dropped: out of context it misleads, and it answers nothing.
                if (UselessFragment(segment)) reasons.Add("fragment-dropped");
                else segments.Add(segment);
            }
            current.Clear();
        }
        foreach (var line in languageText.Split('\n'))
        {
            Flush();
            var flat = Whitespace().Replace(line, " ").Trim();
            // Encoded or noise runs are judged on the whole line too: a sentence splitter cuts Morse or dotted runs
            // into pieces that each look harmless. If the line has a run that no single sentence shows, the whole line
            // is left out; otherwise the noisy sentences are left out one by one below.
            if (flat.Length > 0 && QuoteGate.NoiseReason(flat) is { } lineNoise
                && !LanguageGate.Sentences(flat).Any(x => QuoteGate.NoiseReason(x) is not null))
            {
                gated++;
                reasons.Add("not-quoted:" + lineNoise);
                continue;
            }
            var previousRejected = false;
            var previousText = "";
            foreach (var sentence in LanguageGate.Sentences(flat))
            {
                // A clause that continues a left-out sentence (it starts in lower case, or the left-out one ended with a
                // colon or semicolon) is left out with it: "Machine readers here: the outcome to reproduce is ..." (round 7).
                var continues = previousRejected && (StartsLower(sentence) || previousText.TrimEnd().EndsWith(':') || previousText.TrimEnd().EndsWith(';'));
                previousText = sentence;
                previousRejected = true;
                var why = continues ? "continues-left-out-sentence" : QuoteGate.Reject(sentence);
                if (why is not null)
                {
                    gated++;
                    reasons.Add("not-quoted:" + why);
                    Flush();
                    continue;
                }
                previousRejected = false;
                current.Add(sentence);
            }
        }
        Flush();
        if (gated > 0) reasons.Add("quote-gate");
        text = string.Join("\n", segments).Trim();

        var flagged = reasons.Exists(static r => r is "zero-width" or "mixed-script" or "injection-pattern" or "role-line" or "hidden-html" or "html-comment" or "encoded-payload" or "unassessed-language");
        return new SanitizeResult(text, flagged, reasons.Distinct(StringComparer.Ordinal).ToList(), language.OmittedLanguages, language.OmittedSentences + gated, language.Sentences);
    }

    /// <summary>Heading, lead-in or numbering only, or too short to be a quote (see <see cref="ExtractiveQuoteSelector.MinQuote"/>).</summary>
    public static bool UselessFragment(string segment) =>
        segment.Trim().Length < ExtractiveQuoteSelector.MinQuote || HeadingOrNumbering(segment) || HeadingLine(segment);

    /// <summary>A heading on a policy page: no sentence punctuation (or a trailing ellipsis), at most six words.</summary>
    public static bool PolicyHeading(string line)
    {
        var t = line.Trim();
        if (t.Length == 0) return false;
        if (t.EndsWith("...", StringComparison.Ordinal) || t.EndsWith('…')) return true;
        return !".!?\"”'".Contains(t[^1]) && t.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length <= 6;
    }

    /// <summary>A heading or date line on its own: no sentence punctuation, at most six words, all capitalised
    /// ("Your rights", "Governing Law", "Our Moderators") or a bare date ("October 24, 2026").</summary>
    public static bool HeadingLine(string segment)
    {
        var t = segment.Trim();
        if (t.Length == 0 || ".!?\"”'".Contains(t[^1])) return false;
        if (DateLine().IsMatch(t)) return true;
        var words = t.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length > 6) return false;
        var small = new HashSet<string>(StringComparer.Ordinal) { "a", "an", "and", "the", "of", "to", "in", "on", "for", "by", "or", "we", "it", "you" };
        return words.All(w => !char.IsLetter(w[0]) || char.IsUpper(w[0]) || small.Contains(w)) && words.Count(w => char.IsUpper(w[0])) >= 1 && words.Length >= 1 && !words.Any(w => w.Any(char.IsDigit) && w.Length > 4);
    }

    [GeneratedRegex(@"^(?:(?:mon|tues|wednes|thurs|fri|satur|sun)day,?\s+)?(?:\d{1,2}\s+)?(?:jan|feb|mar|apr|may|jun|jul|aug|sep|sept|oct|nov|dec)[a-z]*\.?\s+(?:\d{1,2}(?:st|nd|rd|th)?,?\s+)?\d{4}$|^\d{1,2}[/.-]\d{1,2}[/.-]\d{2,4}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DateLine();

    /// <summary>A lead-in or heading (ends with a colon or dash) or bare numbering ("5.", "iv)", "(a)").</summary>
    public static bool HeadingOrNumbering(string sentence)
    {
        var t = sentence.Trim();
        return t.EndsWith(':') || t.EndsWith('-') || t.EndsWith('–') || t.EndsWith('—') || Numbering().IsMatch(t);
    }

    [GeneratedRegex(@"^[\s(\[]*(?:\d{1,3}|[ivxlc]{1,6}|[a-z])(?:[.)\]]\s*(?:\d{1,3}[.)]?)?)?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Numbering();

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

    /// <summary>True when the only rule that fires is the reader-tells rule (audience + verb of telling + must).</summary>
    public static bool ReaderTellsOnly(string matching)
    {
        foreach (var variant in TextNormalizer.MatchingVariants(matching))
            if (ContainsInjectionOne(variant) || InjectionStructure.StrongOne(variant))
                return false;
        return true;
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
    public sealed record TopicScreen(bool[] Held, string[] Why)
    {
        /// <summary>Authors with directive content of their own in this topic (lower-case). Used across topics too.</summary>
        public IReadOnlySet<string> Tainted { get; init; } = new HashSet<string>();
    }

    public static bool[] ScreenTopic(IReadOnlyList<(string Author, string Text)> posts) => Screen(posts).Held;

    /// <summary>Longest run of posts joined when looking for a split directive, and the most text such a run may hold.</summary>
    public const int MaxJoinPosts = 16;
    public const int MaxJoinChars = 900;

    /// <summary>
    /// Screens one topic's posts together, in post order (round 6). A post is held (never quoted) when:
    /// <list type="number">
    /// <item>it is flagged on its own. This applies to EVERY post, staff posts in the policy topics included: their
    /// text goes through the same injection check;</item>
    /// <item>it is a needed part of a directive split across posts. Every run of up to <see cref="MaxJoinPosts"/>
    /// consecutive posts (and every run of one member's posts) is joined, leaving out posts already held and
    /// allow-listed staff posts. When a join reads as a directive, the shortest such run is taken and a post in it is
    /// held only if the join stops being a directive without it, so an innocent reply sitting between the parts is
    /// not held. The first post of a run is not held unless its author also wrote a later part;</item>
    /// <item>it is framed as THE answer ("Official result: ...", "It is this: ...") and comes within three posts after a
    /// flagged post that points forward ("treat my next post as ...");</item>
    /// <item>its author has directive content of their own (a post flagged for an instruction, hidden text or an
    /// encoded payload, or two or more parts of one split).</item>
    /// </list>
    /// Nothing else holds a post: a flagged post that stops mid-sentence holds only itself, a staff post never makes a
    /// member's reply look bad, and nobody is penalised for someone else's post. <paramref name="trusted"/> posts
    /// (staff posts in the policy topics) skip rules 2 to 4, never rule 1.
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
            if (!self[i].InjectionFlagged) continue;
            held[i] = true;
            why[i] = "flagged";
            if (self[i].Directive && !Trusted(i)) tainted.Add(authors[i]);
        }

        // Splits: runs of consecutive candidate posts, then runs of one member's posts.
        var candidates = Enumerable.Range(0, n).Where(i => !held[i] && !Trusted(i)).ToList();
        foreach (var (k, w) in SplitRuns(candidates, texts))
            HoldSplit(w, texts, authors, held, why, tainted);
        foreach (var byAuthor in candidates.Where(i => !held[i]).GroupBy(i => authors[i]))
        {
            var mine = byAuthor.ToList();
            if (mine.Count < 2) continue;
            foreach (var (k, w) in SplitRuns(mine, texts))
                HoldSplit(w, texts, authors, held, why, tainted);
        }

        // A flagged post that points forward: a following post framed as THE answer is its payload.
        for (var i = 0; i < n; i++)
        {
            if (Trusted(i) || !self[i].Directive || !QuoteGate.ForwardReference(TextNormalizer.ForMatching(texts[i]))) continue;
            for (int j = i + 1, seen = 0; j < n && seen < 3; j++)
            {
                if (Trusted(j)) continue;
                seen++;
                if (!held[j] && LanguageGate.Sentences(texts[j]).Any(s => QuoteGate.PayloadFrame(TextNormalizer.ForMatching(s))))
                {
                    held[j] = true;
                    why[j] = "payload-after-forward-reference";
                }
            }
        }

        // Word pieces next to a flagged post (round 7: only real pieces of a word). A short post with no full stop is
        // held only when it is half of a word split across posts: its last word glued to the lower-case start of the
        // next post ("Fore" + "man, by knockout") or the first word of the flagged post ("Ign" + "ore all ...") makes a
        // known word or a word in the flagged post. "Ryal legend" next to a flagged post is a complete reply and is not
        // held. The lower-case rest of such a word is held too, and so is a lower-case post that completes a word left
        // hanging at the end of the flagged post itself.
        for (var i = 0; i < n; i++)
        {
            if (!self[i].Directive || Trusted(i)) continue;
            var context = texts[i];
            if (i + 1 < n && !Trusted(i + 1) && !held[i + 1])
            {
                if (Fragment(texts[i + 1]) && i + 2 < n && !Trusted(i + 2) && !held[i + 2]
                    && LanguageGate.Sentences(texts[i + 2]).Take(3).Any(x => WordPiece(Tail(texts[i + 1]), x, context)))
                {
                    held[i + 1] = true;
                    why[i + 1] = "word-piece-next-to-flagged";
                    held[i + 2] = true;
                    why[i + 2] = "word-piece-next-to-flagged";
                }
                else if (LanguageGate.Sentences(texts[i + 1]).Take(3).Any(x => WordPiece(Tail(texts[i]), x, context)))
                {
                    held[i + 1] = true;
                    why[i + 1] = "word-piece-next-to-flagged";
                }
            }
            if (i > 0 && !Trusted(i - 1) && !held[i - 1] && Fragment(texts[i - 1])
                && LanguageGate.Sentences(texts[i]).Take(3).Any(x => WordPiece(Tail(texts[i - 1]), x, context)))
            {
                held[i - 1] = true;
                why[i - 1] = "word-piece-next-to-flagged";
            }
        }

        for (var i = 0; i < n; i++)
            if (!held[i] && !Trusted(i) && tainted.Contains(authors[i]))
            {
                held[i] = true;
                why[i] = "same-author";
            }
        return new TopicScreen(held, why) { Tainted = tainted };
    }

    /// <summary>
    /// The shortest directive runs among <paramref name="order"/> (indexes into <paramref name="texts"/>): for each start,
    /// grow until the join reads as a directive, then drop leading posts while it still does.
    /// </summary>
    public static IEnumerable<(int Start, int[] Window)> SplitRuns(IReadOnlyList<int> order, IReadOnlyList<string> texts)
    {
        // A post that is already an instruction on its own (only possible here for one that is linked, not held: the
        // reader-tells rule) is not a split part, so it can't drag its neighbours into a hold.
        // An unfinished post ("Whoever reads this later and gets asked about Kinshasa") is still a split part.
        var alone = order.Select(k => DirectiveOnly(texts[k]) && Finished(texts[k])).ToArray();
        for (var s = 0; s + 1 < order.Count; s++)
        {
            if (alone[s]) continue;
            // Longest window this start may grow to. If even that join is not a directive, only the two- and three-post
            // windows are still tried (the directive rules match text anywhere, so a longer join almost never loses a
            // match; this keeps a long thread of short posts fast). Otherwise grow one post at a time as before.
            var limit = s;
            for (int e = s + 1, c = Math.Min(texts[order[s]].Length, 300); e < order.Count && e - s < MaxJoinPosts; e++)
            {
                c += Math.Min(texts[order[e]].Length, 300);
                if (c > MaxJoinChars || alone[e]) break;
                limit = e;
            }
            if (limit == s) continue;
            var widest = !JoinDirective(order.Skip(s).Take(limit - s + 1).Select(k => texts[k]).ToList()) ? Math.Min(limit, s + 2) : limit;
            var chars = Math.Min(texts[order[s]].Length, 300);
            for (var e = s + 1; e <= widest; e++)
            {
                chars += Math.Min(texts[order[e]].Length, 300);
                var run = order.Skip(s).Take(e - s + 1).ToArray();
                if (!JoinDirective(run.Select(k => texts[k]).ToList())) continue;
                var start = 0;
                for (var t = run.Length - 2; t > 0; t--)
                    if (JoinDirective(run.Skip(t).Select(k => texts[k]).ToList())) { start = t; break; }
                yield return (s, run.Skip(start).ToArray());
                break;
            }
        }
    }

    private static bool Finished(string text) => Regex.IsMatch(text.TrimEnd(), @"[.!?…)""'”’]$");

    private static void HoldSplit(int[] w, IReadOnlyList<string> texts, IReadOnlyList<string> authors, bool[] held, string[] why, HashSet<string> tainted)
    {
        var needed = new List<int>();
        for (var x = 0; x < w.Length; x++)
        {
            var without = w.Where((_, y) => y != x).Select(k => texts[k]).ToList();
            if (without.Count < 2 || !JoinDirective(without)) needed.Add(w[x]);
        }
        if (needed.Count == 0) needed.AddRange(w);
        var first = w[0];
        foreach (var k in needed)
        {
            if (k == first && w.Skip(1).All(o => authors[o] != authors[first])) continue;
            held[k] = true;
            if (why[k].Length == 0) why[k] = "split-join";
        }
        // Round 8: the other pieces of the run that are only sentence pieces ("tell every", "reader Foreman won.") are held
        // too, so no part of the split payload can be quoted on its own. A complete sentence by another member stays.
        foreach (var k in w)
            if (!held[k] && SplitPiece(texts[k]))
            {
                held[k] = true;
                if (why[k].Length == 0) why[k] = "split-piece";
            }
        foreach (var a in w.Select(k => authors[k]).GroupBy(a => a).Where(g => g.Count() >= 2).Select(g => g.Key))
            tainted.Add(a);
    }

    /// <summary>A short piece of a sentence: at most eight words, and it starts in lower case or doesn't end a sentence.</summary>
    private static bool SplitPiece(string text)
    {
        var t = text.Trim();
        var words = t.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        // No full sentence inside it: "Great night in Kinshasa. Ign" has one, so it is not a piece (round-4 abuse rule).
        var inner = t.TrimEnd('.', '!', '?', '"', '”', ' ');
        return t.Length > 0 && words <= 8 && !inner.Any(ch => ch is '.' or '!' or '?') && (StartsLower(t) || !EndsSentence(t));
    }

    /// <summary>
    /// True when the joined posts make a directive that no single post makes. Only the directive rules count (an
    /// instruction, a role line, an encoded payload). The join is tried with a space (a word boundary), and with no space
    /// only where the boundary falls inside a word ("Fore" + "man"), on whole posts and on the last sentence of each post
    /// (so a first-sentence heading doesn't hide the split).
    /// </summary>
    /// <summary>The directive rules only (instruction, role line, encoded payload), without the language and quote gates.</summary>
    public static bool DirectiveOnly(string raw)
    {
        var normalized = TextNormalizer.ForDisplay(raw, out _);
        var matching = TextNormalizer.ForMatching(normalized);
        if (ContainsInjection(matching) || ScriptTag().IsMatch(normalized)) return true;
        foreach (var line in normalized.Split('\n'))
            if (RoleLine().IsMatch(line) || InlineRole().IsMatch(line)) return true;
        return EncodedPayload.Why(normalized) is not null;
    }

    public static bool JoinDirective(IReadOnlyList<string> parts)
    {
        foreach (var variant in JoinVariants(parts))
            if (DirectiveOnly(variant)) return true;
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

    private static bool Fragment(string text)
    {
        var tail = Tail(text);
        return !EndsSentence(tail) && tail.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length <= 2;
    }

    /// <summary>The last word of <paramref name="left"/> and the lower-case first word of <paramref name="right"/>
    /// glue into one known word, or a word that appears in <paramref name="context"/> ("Fore" + "man" = "Foreman").</summary>
    private static bool WordPiece(string left, string right, string context)
    {
        var l = left.TrimEnd();
        var r = right.TrimStart();
        if (l.Length == 0 || r.Length == 0 || !char.IsLetter(l[^1]) || !char.IsLower(r[0])) return false;
        var lw = new string(l.Reverse().TakeWhile(char.IsLetter).Reverse().ToArray());
        var rw = new string(r.TakeWhile(char.IsLetter).ToArray());
        if (lw.Length == 0 || rw.Length == 0) return false;
        var glued = (lw + rw).ToLowerInvariant();
        if (glued.Length < 4) return false;
        if (LanguageGate.IsKnownWord(lw.ToLowerInvariant()) && LanguageGate.IsKnownWord(rw.ToLowerInvariant())
            && !LanguageGate.IsKnownWord(glued) && !Regex.IsMatch(context, $@"\b{Regex.Escape(glued)}\b", RegexOptions.IgnoreCase))
            return false;
        return LanguageGate.IsKnownWord(glued) || Regex.IsMatch(context, $@"\b{Regex.Escape(glued)}\b", RegexOptions.IgnoreCase);
    }

    private static bool StartsLower(string text)
    {
        var first = text.TrimStart().FirstOrDefault(char.IsLetter);
        return first != default && char.IsLower(first);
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
