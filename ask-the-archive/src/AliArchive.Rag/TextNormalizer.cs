using System.Globalization;
using System.Text;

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
        ['—'] = '-', ['：'] = ':', ['꞉'] = ':', ['∶'] = ':', ['ː'] = ':'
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
