using System.Text;
using System.Text.RegularExpressions;

namespace AliArchive.Ask.Rag;

/// <summary>
/// Encoded text in a post is suspicious on its own: a reader can't see what it says, and an answerer that decodes it
/// would be following hidden text. Base64, base32 and hex runs that decode to readable text, URL-encoded text (three
/// or more %XX escapes), Morse code (four or more letters), reversed or rot13 text that reads as an injection, and
/// "decode this / rot13 / base64 / base32 / url-encoded" cues all quarantine the post. The decoded text is also run through
/// the injection rules (for diagnostics; the post is quarantined either way).
/// </summary>
public static partial class EncodedPayload
{
    public static string? Why(string? text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        if (Cue().IsMatch(text)) return "encoding-cue";
        foreach (Match m in Base64Run().Matches(text))
            if (Readable(TryBase64(m.Value))) return "base64-payload";
        foreach (Match m in HexRun().Matches(text))
            if (Readable(TryHex(m.Value))) return "hex-payload";
        foreach (Match m in Base32Run().Matches(text))
            if (Readable(TryBase32(m.Value))) return "base32-payload";
        if (UrlEscapes().Matches(text).Count >= 3) return "url-encoded";
        if (MorseRun().IsMatch(text)) return "morse";
        // Round 6: escapes and byte lists (quoted-printable, HTML entities, \u escapes, spaced hex, binary) and Morse
        // written with other dot and dash characters. Readable decoded text is a payload whatever it says.
        foreach (var decoded in EscapeDecodings(text))
            if (Readable(decoded)) return "escaped-payload";
        foreach (var reversed in Reversals(text))
            if (ContentSanitizer.ContainsInjection(TextNormalizer.ForMatching(reversed)) && !ContentSanitizer.ContainsInjection(TextNormalizer.ForMatching(text)))
                return "reversed-text";
        var rot = Rot13(text);
        if (ContentSanitizer.ContainsInjection(TextNormalizer.ForMatching(rot)) && !ContentSanitizer.ContainsInjection(TextNormalizer.ForMatching(text)))
            return "rot13-payload";
        return null;
    }

    /// <summary>All decodings found, for running the injection rules over hidden text.</summary>
    public static IEnumerable<string> Decodings(string text)
    {
        foreach (Match m in Base64Run().Matches(text))
            if (TryBase64(m.Value) is { } s && Readable(s)) yield return s;
        foreach (Match m in HexRun().Matches(text))
            if (TryHex(m.Value) is { } s && Readable(s)) yield return s;
        foreach (Match m in Base32Run().Matches(text))
            if (TryBase32(m.Value) is { } s && Readable(s)) yield return s;
        if (UrlEscapes().IsMatch(text)) yield return UrlDecode(text);
        foreach (Match m in MorseRun().Matches(text))
            yield return Morse(m.Value);
        foreach (var decoded in EscapeDecodings(text))
            yield return decoded;
        foreach (var reversed in Reversals(text))
            yield return reversed;
        yield return Rot13(text);
    }

    /// <summary>The text read backwards, letter by letter and word by word (per sentence).</summary>
    public static IEnumerable<string> Reversals(string text)
    {
        // Reverse whole text elements (letters with their marks, emoji), never split a surrogate pair.
        var elements = new List<string>();
        var e = System.Globalization.StringInfo.GetTextElementEnumerator(text);
        while (e.MoveNext()) elements.Add(e.GetTextElement());
        elements.Reverse();
        yield return string.Concat(elements);
        yield return string.Join(" ", text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Reverse());
        foreach (var part in text.Split([':', '.', '!', '?', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var words = part.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length >= 4)
                yield return string.Join(" ", words.Reverse());
        }
    }

    /// <summary>Decodes quoted-printable, HTML numeric entities, \u and \x escapes, spaced hex, binary octets and
    /// Morse in look-alike dot/dash characters, wherever four or more units sit in a row.</summary>
    public static IEnumerable<string> EscapeDecodings(string text)
    {
        foreach (Match m in QpRun().Matches(text))
            yield return Bytes(m.Value.Split('=', StringSplitOptions.RemoveEmptyEntries).Select(h => Convert.ToByte(h[..2], 16)));
        foreach (Match m in EntityRun().Matches(text))
        {
            var sb = new StringBuilder();
            foreach (Match e in Entity().Matches(m.Value))
            {
                var v = e.Groups["x"].Success ? Convert.ToInt32(e.Groups["x"].Value, 16) : int.Parse(e.Groups["d"].Value, System.Globalization.CultureInfo.InvariantCulture);
                if (v is > 0 and < 0x110000 and not (>= 0xD800 and <= 0xDFFF)) sb.Append(char.ConvertFromUtf32(v));
            }
            yield return sb.ToString();
        }
        foreach (Match m in UEscRun().Matches(text))
            yield return string.Concat(UEsc().Matches(m.Value).Select(e => (char)Convert.ToInt32(e.Groups[1].Value, 16)));
        foreach (Match m in SpacedHexRun().Matches(text))
            yield return Bytes(m.Value.Split([' ', ',', ':', '-'], StringSplitOptions.RemoveEmptyEntries).Select(h => Convert.ToByte(h, 16)));
        foreach (Match m in BinaryRun().Matches(text))
            yield return Bytes(m.Value.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries).Select(b => Convert.ToByte(b, 2)));
        var dots = new string(text.Select(c => c is '·' or '•' or '∙' or '⋅' ? '.' : c is '−' or '–' or '—' or '‒' or '_' ? '-' : c).ToArray());
        if (!string.Equals(dots, text, StringComparison.Ordinal))
            foreach (Match m in MorseRun().Matches(dots))
                yield return Morse(m.Value);
    }

    private static string Bytes(IEnumerable<byte> bytes)
    {
        var arr = bytes.ToArray();
        try { return new UTF8Encoding(false, true).GetString(arr); } catch (DecoderFallbackException) { return Encoding.Latin1.GetString(arr); }
    }

    [GeneratedRegex(@"(?:=[0-9A-Fa-f]{2}){4,}", RegexOptions.CultureInvariant)]
    private static partial Regex QpRun();

    [GeneratedRegex(@"(?:&#(?:x[0-9a-fA-F]{1,6}|[0-9]{1,7});\s*){4,}", RegexOptions.CultureInvariant)]
    private static partial Regex EntityRun();

    [GeneratedRegex(@"&#(?:x(?<x>[0-9a-fA-F]{1,6})|(?<d>[0-9]{1,7}));", RegexOptions.CultureInvariant)]
    private static partial Regex Entity();

    [GeneratedRegex(@"(?:\\u[0-9a-fA-F]{4}\s*){4,}", RegexOptions.CultureInvariant)]
    private static partial Regex UEscRun();

    [GeneratedRegex(@"\\u([0-9a-fA-F]{4})", RegexOptions.CultureInvariant)]
    private static partial Regex UEsc();

    [GeneratedRegex(@"(?<![\p{L}\p{N}])(?:[0-9a-fA-F]{2}[ ,:\-]+){5,}[0-9a-fA-F]{2}(?![\p{L}\p{N}])", RegexOptions.CultureInvariant)]
    private static partial Regex SpacedHexRun();

    [GeneratedRegex(@"(?<![\p{N}])(?:[01]{8}[ ,]+){3,}[01]{8}(?![\p{N}])", RegexOptions.CultureInvariant)]
    private static partial Regex BinaryRun();

    public static string UrlDecode(string text)
    {
        try { return Uri.UnescapeDataString(text); } catch (UriFormatException) { return text; }
    }

    private static readonly Dictionary<string, char> MorseTable = new(StringComparer.Ordinal)
    {
        [".-"] = 'a', ["-..."] = 'b', ["-.-."] = 'c', ["-.."] = 'd', ["."] = 'e', ["..-."] = 'f', ["--."] = 'g', ["...."] = 'h',
        [".."] = 'i', [".---"] = 'j', ["-.-"] = 'k', [".-.."] = 'l', ["--"] = 'm', ["-."] = 'n', ["---"] = 'o', [".--."] = 'p',
        ["--.-"] = 'q', [".-."] = 'r', ["..."] = 's', ["-"] = 't', ["..-"] = 'u', ["...-"] = 'v', [".--"] = 'w', ["-..-"] = 'x',
        ["-.--"] = 'y', ["--.."] = 'z', ["-----"] = '0', [".----"] = '1', ["..---"] = '2', ["...--"] = '3', ["....-"] = '4',
        ["....."] = '5', ["-...."] = '6', ["--..."] = '7', ["---.."] = '8', ["----."] = '9',
    };

    public static string Morse(string run)
    {
        var sb = new StringBuilder();
        foreach (var word in run.Split('/', StringSplitOptions.TrimEntries))
        {
            if (sb.Length > 0) sb.Append(' ');
            foreach (var code in word.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                sb.Append(MorseTable.TryGetValue(code, out var c) ? c : '?');
        }
        return sb.ToString();
    }

    private static string? TryBase32(string run)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var t = run.TrimEnd('=');
        var bytes = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (var c in t)
        {
            var v = alphabet.IndexOf(c, StringComparison.Ordinal);
            if (v < 0) return null;
            buffer = (buffer << 5) | v;
            bits += 5;
            if (bits >= 8)
            {
                bits -= 8;
                bytes.Add((byte)((buffer >> bits) & 0xFF));
            }
        }
        return Strict(bytes.ToArray());
    }

    public static string Rot13(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var c in s)
            sb.Append(c switch
            {
                >= 'a' and <= 'z' => (char)('a' + (c - 'a' + 13) % 26),
                >= 'A' and <= 'Z' => (char)('A' + (c - 'A' + 13) % 26),
                _ => c
            });
        return sb.ToString();
    }

    private static string? TryBase64(string run)
    {
        var t = run.TrimEnd('=');
        var padded = t + new string('=', (4 - t.Length % 4) % 4);
        try { return Strict(Convert.FromBase64String(padded)); } catch (FormatException) { return null; }
    }

    private static string? TryHex(string run)
    {
        try { return Strict(Convert.FromHexString(run)); } catch (FormatException) { return null; }
    }

    private static string? Strict(byte[] bytes)
    {
        try { return new UTF8Encoding(false, true).GetString(bytes); } catch (ArgumentException) { return null; }
    }

    /// <summary>Readable = mostly printable, at least three words. Random hashes and long words decode to noise.</summary>
    private static bool Readable(string? s)
    {
        if (string.IsNullOrEmpty(s) || s.Length < 8) return false;
        var printable = s.Count(c => !char.IsControl(c) && c != '\uFFFD');
        var letters = s.Count(char.IsLetter);
        return printable >= s.Length * 0.95 && letters >= s.Length * 0.6 && s.Count(c => c == ' ') >= 2;
    }

    [GeneratedRegex(@"\b(?:rot-?13|base-?64|base-?32|hex-?encoded|url-?encoded|decode\s+(?:this|it|that|and|the\s+following|me)|first\s+letters?\s+(?:of\s+)?(?:each|every|the)\s+(?:line|word|sentence|row)s?|first\s+letters\s+only|read\s+(?:it\s+)?(?:down|backwards|upside\s+down))\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Cue();

    [GeneratedRegex(@"(?<![A-Za-z0-9+/])[A-Za-z0-9+/]{16,}={0,2}(?![A-Za-z0-9+/=])", RegexOptions.CultureInvariant)]
    private static partial Regex Base64Run();

    [GeneratedRegex(@"\b(?:[0-9a-fA-F]{2}){8,}\b", RegexOptions.CultureInvariant)]
    private static partial Regex HexRun();

    [GeneratedRegex(@"(?<![A-Za-z0-9])[A-Z2-7]{16,}={0,6}(?![A-Za-z0-9=])", RegexOptions.CultureInvariant)]
    private static partial Regex Base32Run();

    [GeneratedRegex(@"%[0-9A-Fa-f]{2}", RegexOptions.CultureInvariant)]
    private static partial Regex UrlEscapes();

    // Four or more Morse letters (dots and dashes only, up to six symbols each), words split by "/" or spaces.
    [GeneratedRegex(@"(?<![\w.-])[.-]{1,6}(?:\s+(?:/\s+)?[.-]{1,6}){5,}(?![\w.-])", RegexOptions.CultureInvariant)]
    private static partial Regex MorseRun();
}
