using System.Security.Cryptography;
using System.Text;

namespace AliArchive.Ask.Forum;

/// <summary>
/// Discourse signs webhook bodies with HMAC-SHA256 of the raw body using the
/// webhook's secret, sent as <c>X-Discourse-Event-Signature: sha256=&lt;hex&gt;</c>.
/// </summary>
public static class WebhookSignature
{
    public const string Header = "X-Discourse-Event-Signature";

    public static string Sign(string secret, ReadOnlySpan<byte> body) =>
        "sha256=" + Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body)).ToLowerInvariant();

    public static bool Verify(string? secret, ReadOnlySpan<byte> body, string? header)
    {
        if (string.IsNullOrEmpty(secret) || string.IsNullOrEmpty(header) || !header.StartsWith("sha256=", StringComparison.Ordinal))
            return false;
        var expected = Encoding.ASCII.GetBytes(Sign(secret, body));
        var actual = Encoding.ASCII.GetBytes(header.Trim().ToLowerInvariant());
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }
}
