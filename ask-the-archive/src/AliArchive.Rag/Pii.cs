using System.Text.RegularExpressions;

namespace AliArchive.Ask.Rag;

/// <summary>
/// Personal data that must never be quoted: phone numbers (North American and UK formats) and IP addresses
/// (v4 and v6). Emails are handled by the sanitizer and verifier. Used on indexed text and again on the answer.
/// </summary>
public static partial class Pii
{
    public static string RedactPhones(string text) => UkPhone().Replace(NaPhone().Replace(text, "[redacted-phone]"), "[redacted-phone]");

    public static string RedactIps(string text)
    {
        text = Ipv4().Replace(text, "[redacted-ip]");
        return Ipv6Candidate().Replace(text, m => LooksLikeIpv6(m.Value) ? "[redacted-ip]" : m.Value);
    }

    private static volatile string[] _denied = [];

    /// <summary>
    /// Names that must never be quoted (the operator, real names). Loaded at start-up from the file named by
    /// ASK_DENYLIST_FILE, one term per line, '#' for comments. The list is never committed.
    /// </summary>
    public static void SetDenylist(IEnumerable<string> terms) =>
        _denied = terms.Select(t => t.Trim()).Where(t => t.Length >= 3 && !t.StartsWith('#')).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    public static int DenylistCount => _denied.Length;

    public static string RedactDenied(string text)
    {
        foreach (var t in _denied)
        {
            text = Regex.Replace(text, @"(?<!\w)" + Regex.Escape(t) + @"(?!\w)", "[redacted-name]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            // Also each word of a multi-word name on its own (surnames are often used alone).
            foreach (var w in t.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length >= 4 && w.Any(char.IsUpper)))
                text = Regex.Replace(text, @"(?<!\w)" + Regex.Escape(w) + @"(?!\w)", "[redacted-name]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }
        return text;
    }

    public static bool ContainsDenied(string text) => !ReferenceEquals(text, null) && RedactDenied(text) != text;

    public static bool ContainsPhoneOrIp(string text) =>
        ContainsDenied(text) || NaPhone().IsMatch(text) || UkPhone().IsMatch(text) || Ipv4().IsMatch(text)
        || Ipv6Candidate().Matches(text).Any(m => LooksLikeIpv6(m.Value));

    // A clock time such as 2:03:45 has colons but no hex letters and no "::", so it is left alone.
    private static bool LooksLikeIpv6(string s) =>
        s.Contains("::", StringComparison.Ordinal) || s.Count(c => c == ':') >= 7 || s.Any(c => c is >= 'a' and <= 'f' or >= 'A' and <= 'F');

    [GeneratedRegex(@"(?<!\d)(?:\+?\d{1,3}[\s.-]?)?\(?\d{3}\)?[\s.-]\d{3}[\s.-]\d{4}(?!\d)", RegexOptions.CultureInvariant)]
    private static partial Regex NaPhone();

    // UK: +44 / 0044 / 0, then 9–10 more digits in the usual groupings (020 7946 0958, 07700 900123, +44 (0)161 496 0000).
    [GeneratedRegex(@"(?<![\d.])(?:(?:\+|00)44\s?(?:\(0\)\s?)?|\(?0)\d{2,4}\)?[\s-]?\d{3,4}[\s-]?\d{3,4}(?![\d.])", RegexOptions.CultureInvariant)]
    private static partial Regex UkPhone();

    [GeneratedRegex(@"(?<![\d.])(?:(?:25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)\.){3}(?:25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)(?![\d.])", RegexOptions.CultureInvariant)]
    private static partial Regex Ipv4();

    [GeneratedRegex(@"(?<![0-9A-Fa-f:])(?:[0-9A-Fa-f]{0,4}:){2,7}[0-9A-Fa-f]{0,4}(?![0-9A-Fa-f:])", RegexOptions.CultureInvariant)]
    private static partial Regex Ipv6Candidate();
}
