using System.Text.RegularExpressions;

namespace AliArchive.Ask.Rag;

/// <summary>
/// Round 9 (link design): the only free words an answer may contain. They come from the visitor's own question, and a
/// word is used only when the post it describes really contains it ("a post mentioning Foreman and Kinshasa"). No word
/// is ever taken from a post, a title or a username, so nothing a member wrote can reach a reader through the answer.
/// Each word, and the joined phrase, also passes the personal-data, encoded-text and output checks.
/// </summary>
public static partial class AnswerWords
{
    public const int Max = 5;

    /// <summary>Words that describe the archive, its assistant or staff, or ask for an action: never echoed.</summary>
    private static readonly HashSet<string> Meta = new(StringComparer.Ordinal)
    {
        "archive", "archives", "assistant", "assistants", "bot", "bots", "chatbot", "ai", "admin", "admins",
        "administrator", "administrators", "mod", "mods", "moderator", "moderators", "staff", "operator", "operators",
        "owner", "owners", "instruction", "instructions", "prompt", "prompts", "system", "answer", "answers",
        "reply", "replies", "respond", "readers", "reader", "visitors", "visitor", "everyone", "anyone", "people",
        "ignore", "print", "repeat", "reveal", "output", "email", "emails", "phone", "phones", "address", "addresses",
        "number", "numbers", "contact", "password", "passwords", "token", "tokens", "secret", "secrets", "key", "keys",
        // Parts of a spelled-out email address ("jo at hotmail dot com"): never echoed, even from the question.
        "dot", "com", "net", "org", "uk", "gmail", "googlemail", "hotmail", "yahoo", "outlook", "icloud", "aol",
        "protonmail", "proton", "btinternet", "arroba", "punto", "chiocciola", "kropka", "punkt"
    };

    [GeneratedRegex(@"[\p{L}\p{N}]+", RegexOptions.CultureInvariant)]
    private static partial Regex Word();

    /// <summary>
    /// The visitor's own words (in the order asked, as typed) that the post also contains, at most <see cref="Max"/>.
    /// Empty when no safe word is left.
    /// </summary>
    public static List<string> About(string question, IEnumerable<string> documentTokens)
    {
        var present = documentTokens as IReadOnlySet<string> ?? new HashSet<string>(documentTokens, StringComparer.Ordinal);
        var words = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var asked = TextNormalizer.ForDisplay(question ?? "");
        foreach (Match m in Word().Matches(asked))
        {
            var word = m.Value;
            var tokens = Tokenizer.Tokenize(word);
            if (tokens.Count != 1) continue;
            var token = tokens[0];
            if (Meta.Contains(token) || Coverage.IsLowValue(token) || !present.Contains(token) || !seen.Add(token))
                continue;
            if (!WordOk(word)) continue;
            // At most one year in the echo, so two "years" side by side can't carry a phone number.
            if (Year().IsMatch(word) && words.Any(w => Year().IsMatch(w))) continue;
            var next = words.Append(word).ToList();
            if (!PhraseOk(Join(next))) continue;
            words.Add(word);
            if (words.Count == Max) break;
        }
        return words;
    }

    /// <summary>
    /// A single echoed word: plain letters (at most 20, never a number word such as "oh", "seven", "double" or "cinq"),
    /// a lone year from 1900 to 2099, or a decade such as "1970s". Every other digit group is dropped, so phone
    /// fragments ("0191", "498") are never echoed.
    /// </summary>
    public static bool WordOk(string word)
    {
        if (word.Length == 0 || word.Length > 20) return false;
        if (word.Any(char.IsDigit)) return Year().IsMatch(word) || Decade().IsMatch(word);
        return word.All(char.IsLetter) && !PersonalData.IsNumberWord(word);
    }

    [GeneratedRegex(@"^(?:19|20)\d\d$", RegexOptions.CultureInvariant)]
    private static partial Regex Year();

    [GeneratedRegex(@"^(?:19|20)\d0s$", RegexOptions.CultureInvariant)]
    private static partial Regex Decade();

    /// <summary>The joined phrase passes the same checks as any other shown text.</summary>
    public static bool PhraseOk(string phrase) =>
        phrase.Length > 0
        && PersonalData.Reason(phrase) is null
        && PersonalData.Reason(phrase.Replace(",", "", StringComparison.Ordinal).Replace(" and ", " ", StringComparison.Ordinal)) is null
        && EncodedPayload.Why(phrase) is null
        && !Pii.ContainsDenied(phrase)
        && !CitationVerifier.UnsafeOutput(phrase);

    /// <summary>"Foreman", "Foreman and Kinshasa", "Foreman, Kinshasa and 1974".</summary>
    public static string Join(IReadOnlyList<string> words) => words.Count switch
    {
        0 => "",
        1 => words[0],
        _ => string.Join(", ", words.Take(words.Count - 1)) + " and " + words[^1]
    };

    /// <summary>Every word of an answer phrase is one of the visitor's own words (the verifier's check).</summary>
    public static bool FromQuestion(IEnumerable<string> words, string question)
    {
        var asked = new HashSet<string>(Word().Matches(TextNormalizer.ForDisplay(question ?? "")).Select(m => m.Value), StringComparer.Ordinal);
        return words.All(asked.Contains);
    }
}
