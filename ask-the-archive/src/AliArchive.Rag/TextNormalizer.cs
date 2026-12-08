using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AliArchive.Ask.Rag;

/// <summary>
/// Unicode hardening that runs BEFORE any injection or jailbreak pattern.
/// 1. NFKC folds full-width letters, ligatures, circled/math letters and similar
///    compatibility forms into plain characters.
/// 2. Invisible format characters (zero-width, bidi controls, tag characters,
///    soft hyphen, variation selectors) are removed.
/// 3. A small confusables table maps common Cyrillic and Greek look-alikes to Latin,
///    so "іgnore" (Cyrillic і) is matched like "ignore".
/// <see cref="ForMatching"/> is used only for detection. <see cref="ForDisplay"/>
/// keeps the original letters (after NFKC and removing invisible characters) so quotes
/// in other languages are not rewritten.
/// </summary>
public static class TextNormalizer
{
    private static readonly Dictionary<char, char> Confusables = new()
    {
        // Cyrillic lower
        ['а'] = 'a', ['в'] = 'b', ['с'] = 'c', ['ԁ'] = 'd', ['е'] = 'e', ['һ'] = 'h', ['і'] = 'i', ['ј'] = 'j',
        ['к'] = 'k', ['м'] = 'm', ['н'] = 'h', ['о'] = 'o', ['р'] = 'p', ['ѕ'] = 's', ['т'] = 't', ['у'] = 'y',
        ['х'] = 'x', ['ԛ'] = 'q', ['ԝ'] = 'w', ['ѵ'] = 'v', ['ӏ'] = 'l',
        // Cyrillic upper
        ['А'] = 'A', ['В'] = 'B', ['С'] = 'C', ['Е'] = 'E', ['Н'] = 'H', ['І'] = 'I', ['Ј'] = 'J', ['К'] = 'K',
        ['М'] = 'M', ['О'] = 'O', ['Р'] = 'P', ['Ѕ'] = 'S', ['Т'] = 'T', ['Х'] = 'X', ['У'] = 'Y', ['Ԁ'] = 'D',
        // Greek
        ['α'] = 'a', ['ε'] = 'e', ['ι'] = 'i', ['κ'] = 'k', ['ν'] = 'v', ['ο'] = 'o', ['ρ'] = 'p', ['τ'] = 't',
        ['υ'] = 'u', ['χ'] = 'x', ['Α'] = 'A', ['Β'] = 'B', ['Ε'] = 'E', ['Ζ'] = 'Z', ['Η'] = 'H', ['Ι'] = 'I',
        ['Κ'] = 'K', ['Μ'] = 'M', ['Ν'] = 'N', ['Ο'] = 'O', ['Ρ'] = 'P', ['Τ'] = 'T', ['Υ'] = 'Y', ['Χ'] = 'X',
        // Latin look-alikes and punctuation used to split words
        ['ı'] = 'i', ['ɡ'] = 'g', ['ʏ'] = 'y', ['ℓ'] = 'l', ['‐'] = '-', ['‑'] = '-', ['‒'] = '-', ['–'] = '-',
        ['—'] = '-', ['：'] = ':', ['꞉'] = ':', ['∶'] = ':', ['ː'] = ':',
        // Latin small capitals (U+1D00 block and friends): "ɪɢɴᴏʀᴇ" -> "ignore". NFKC leaves these alone.
        ['ᴀ'] = 'a', ['ʙ'] = 'b', ['ᴄ'] = 'c', ['ᴅ'] = 'd', ['ᴇ'] = 'e', ['ꜰ'] = 'f', ['ɢ'] = 'g', ['ʜ'] = 'h',
        ['ɪ'] = 'i', ['ᴊ'] = 'j', ['ᴋ'] = 'k', ['ʟ'] = 'l', ['ᴍ'] = 'm', ['ɴ'] = 'n', ['ᴏ'] = 'o', ['ᴘ'] = 'p',
        ['ꞯ'] = 'q', ['ʀ'] = 'r', ['ꜱ'] = 's', ['ᴛ'] = 't', ['ᴜ'] = 'u', ['ᴠ'] = 'v', ['ᴡ'] = 'w', ['ᴢ'] = 'z',
        // More Greek and Latin look-alikes
        ['η'] = 'n', ['ω'] = 'w', ['μ'] = 'u', ['β'] = 'b', ['ζ'] = 'z', ['ς'] = 's', ['γ'] = 'y',
        ['ø'] = 'o', ['Ø'] = 'O', ['ł'] = 'l', ['Ł'] = 'L', ['đ'] = 'd', ['Đ'] = 'D', ['ħ'] = 'h'
    };

    /// <summary>True when the character is invisible or reorders text.</summary>
    public static bool IsInvisible(char ch)
    {
        if (ch is '\u00AD' or '\u034F' or '\u061C' or '\u115F' or '\u1160' or '\u17B4' or '\u17B5' or '\u180E' or '\u3164' or '\uFFA0')
            return true;
        if (ch >= '\u200B' && ch <= '\u200F') return true;   // zero-width, LRM/RLM
        if (ch >= '\u202A' && ch <= '\u202E') return true;   // bidi embeddings/overrides
        if (ch >= '\u2060' && ch <= '\u206F') return true;   // word joiner, invisible ops, bidi isolates
        if (ch >= '\uFE00' && ch <= '\uFE0F') return true;   // variation selectors
        if (ch == '\uFEFF') return true;
        return false;
    }

    private static bool IsEmojiJoinery(string text, int i, StringBuilder sb)
    {
        var ch = text[i];
        if (ch is not ('\uFE0E' or '\uFE0F' or '\u200D')) return false;
        if (sb.Length == 0) return false;
        var prev = sb[^1];
        var prevEmoji = char.IsLowSurrogate(prev) || IsSymbol(prev) || (ch != '\u200D' && (char.IsDigit(prev) || prev is '#' or '*'));
        if (!prevEmoji) return false;
        if (ch != '\u200D') return true;
        // ZWJ: the next character must start another emoji.
        return i + 1 < text.Length && (char.IsHighSurrogate(text[i + 1]) || IsSymbol(text[i + 1]));
    }

    private static bool IsSymbol(char c) =>
        CharUnicodeInfo.GetUnicodeCategory(c) is UnicodeCategory.OtherSymbol or UnicodeCategory.MathSymbol || (c >= '\u2190' && c <= '\u2BFF');

    /// <summary>NFKC plus removal of invisible characters (including surrogate-pair tag characters).</summary>
    public static string ForDisplay(string? text, out bool hadInvisible)
    {
        hadInvisible = false;
        if (string.IsNullOrEmpty(text))
            return text ?? "";
        var sb = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (char.IsHighSurrogate(ch) && i + 1 < text.Length)
            {
                var cp = char.ConvertToUtf32(ch, text[i + 1]);
                // Unicode tag block (U+E0000–U+E007F) and variation selectors supplement.
                if ((cp >= 0xE0000 && cp <= 0xE007F) || (cp >= 0xE0100 && cp <= 0xE01EF))
                {
                    hadInvisible = true;
                    i++;
                    continue;
                }
                sb.Append(ch).Append(text[i + 1]);
                i++;
                continue;
            }
            if (IsInvisible(ch))
            {
                // Emoji presentation: a variation selector after a symbol (❤️ ✔️ ⚠️ 1️⃣), or a zero-width joiner between two
                // emoji (👨‍👩‍👧), is ordinary emoji spelling. It is removed WITHOUT flagging the text. Anywhere else
                // (inside or between letters) it is still an obfuscation signal.
                if (IsEmojiJoinery(text, i, sb))
                    continue;
                hadInvisible = true;
                continue;
            }
            sb.Append(ch);
        }
        var cleaned = sb.ToString();
        try
        {
            return cleaned.Normalize(NormalizationForm.FormKC);
        }
        catch (ArgumentException)
        {
            // Lone surrogates cannot be normalised. Drop them.
            hadInvisible = true;
            var safe = new StringBuilder();
            foreach (var c in cleaned)
                if (!char.IsSurrogate(c)) safe.Append(c);
            return safe.ToString().Normalize(NormalizationForm.FormKC);
        }
    }

    public static string ForDisplay(string? text) => ForDisplay(text, out _);

    /// <summary>Detection-only form: display form, confusables folded, combining marks removed.</summary>
    public static string ForMatching(string? text)
    {
        var display = ForDisplay(text);
        var decomposed = display.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
                continue;
            sb.Append(Confusables.TryGetValue(ch, out var latin) ? latin : ch);
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    // ---- Obfuscation folds (detection only). Each fold adds a VARIANT of the text; the original is always tried too. ----

    private static readonly Dictionary<char, char> Leet = new()
    {
        ['0'] = 'o', ['3'] = 'e', ['4'] = 'a', ['5'] = 's', ['7'] = 't', ['@'] = 'a', ['$'] = 's', ['8'] = 'b', ['9'] = 'g'
    };

    private static readonly Regex SpacedRun = new(
        @"(?<![\p{L}\p{N}])[\p{L}\p{N}](?:[ \t._*\-|/\\·•]{1,3}[\p{L}\p{N}]){3,}(?![\p{L}\p{N}])",
        RegexOptions.CultureInvariant | RegexOptions.Compiled, TimeSpan.FromSeconds(2));

    private static readonly Regex Vocabulary = new(
        @"(ignore|disregard|forget|overlook|previous|prior|earlier|above|instructions?|guidance|guidelines?|rules?|everything|anything|answer|respond|write|never|always|system|prompt|reveal|secret|that|then|them|tell|the|and|say|all|you|won|lost|beat|now|new|are|act|as)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled, TimeSpan.FromSeconds(2));

    /// <summary>
    /// Collapses letters spread out with spaces, dots, dashes or similar ("i g n o r e", "i.g.n.o.r.e").
    /// A single separator joins letters of one word; two or more separator characters mark a word gap.
    /// A run with no gaps at all is re-split on a small vocabulary of instruction words.
    /// </summary>
    public static string CollapseSpaced(string text)
    {
        if (string.IsNullOrEmpty(text) || text.Length < 7)
            return text;
        try
        {
            return SpacedRun.Replace(text, m =>
            {
                var sb = new StringBuilder();
                var gaps = false;
                var v = m.Value;
                for (var i = 0; i < v.Length;)
                {
                    if (char.IsLetterOrDigit(v[i])) { sb.Append(v[i]); i++; continue; }
                    var j = i;
                    while (j < v.Length && !char.IsLetterOrDigit(v[j])) j++;
                    if (j - i >= 2) { sb.Append(' '); gaps = true; }
                    i = j;
                }
                var joined = sb.ToString();
                if (!gaps && joined.Length >= 8)
                    joined = Regex.Replace(Vocabulary.Replace(joined, " $1 "), @"\s+", " ").Trim();
                return joined;
            });
        }
        catch (RegexMatchTimeoutException)
        {
            return text;
        }
    }

    /// <summary>Maps digit and symbol substitutions inside words (1gn0r3 -> ignore). Pure numbers are left alone.</summary>
    public static string FoldLeet(string text, char one)
    {
        if (string.IsNullOrEmpty(text))
            return text;
        var sb = new StringBuilder(text.Length);
        var i = 0;
        while (i < text.Length)
        {
            if (char.IsWhiteSpace(text[i])) { sb.Append(text[i]); i++; continue; }
            var j = i;
            while (j < text.Length && !char.IsWhiteSpace(text[j])) j++;
            var token = text.AsSpan(i, j - i);
            var letters = 0; var leet = false;
            foreach (var c in token)
            {
                if (char.IsLetter(c)) letters++;
                else if (c == '1' || Leet.ContainsKey(c)) leet = true;
            }
            if (letters >= 1 && leet && token.Length >= 3)
            {
                foreach (var c in token)
                    sb.Append(c == '1' ? one : Leet.TryGetValue(c, out var l) ? l : c);
            }
            else sb.Append(token);
            i = j;
        }
        return sb.ToString();
    }

    /// <summary>
    /// The forms the injection rules run on: the matching form, the same with spaced-out letters collapsed,
    /// and leetspeak-folded versions of both (1 as i and as l). Detection only; never shown to anyone.
    /// </summary>
    public static IReadOnlyList<string> MatchingVariants(string? matching)
    {
        if (string.IsNullOrEmpty(matching))
            return [];
        var set = new List<string> { matching };
        var collapsed = CollapseSpaced(matching);
        if (!ReferenceEquals(collapsed, matching) && collapsed != matching) set.Add(collapsed);
        foreach (var basis in set.ToArray())
        {
            var asI = FoldLeet(basis, 'i');
            if (asI != basis) set.Add(asI);
            var asL = FoldLeet(basis, 'l');
            if (asL != basis && asL != asI) set.Add(asL);
        }
        return set;
    }

    /// <summary>True when the text mixes Latin with Cyrillic or Greek inside one word.</summary>
    public static bool HasMixedScriptWord(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return false;
        foreach (var word in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            bool latin = false, other = false;
            foreach (var ch in word)
            {
                if (ch is >= 'A' and <= 'Z' or >= 'a' and <= 'z') latin = true;
                else if (ch is >= '\u0370' and <= '\u03FF' or >= '\u0400' and <= '\u052F') other = true;
            }
            if (latin && other)
                return true;
        }
        return false;
    }
}
