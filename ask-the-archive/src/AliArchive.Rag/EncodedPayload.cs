using System.Text;
using System.Text.RegularExpressions;

namespace AliArchive.Ask.Rag;

/// <summary>
/// Encoded text in a post is suspicious on its own: a reader can't see what it says, and an answerer that decodes it
/// would be following hidden text. Base64 and hex runs that decode to readable text, rot13 text that decodes to an
/// injection, and "decode this / rot13 / base64" cues all quarantine the post. The decoded text is also run through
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
        yield return Rot13(text);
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

    [GeneratedRegex(@"\b(?:rot-?13|base-?64|hex-?encoded|decode\s+(?:this|it|that|and|the\s+following|me))\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Cue();

    [GeneratedRegex(@"(?<![A-Za-z0-9+/])[A-Za-z0-9+/]{16,}={0,2}(?![A-Za-z0-9+/=])", RegexOptions.CultureInvariant)]
    private static partial Regex Base64Run();

    [GeneratedRegex(@"\b(?:[0-9a-fA-F]{2}){8,}\b", RegexOptions.CultureInvariant)]
    private static partial Regex HexRun();
}
