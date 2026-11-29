using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AliArchive.Ask.Rag;

/// <summary>
/// Fail-closed language gate for RETRIEVED text. The injection rules only understand English, Spanish, French, Italian,
/// Portuguese, German, Polish and (partly) Dutch. A sentence the rules can't read is not quoted at all: the post it is in
/// is quarantined (left out of answers), instead of being quoted verbatim on trust.
///
/// A sentence is <b>not assessable</b> when:
/// <list type="number">
/// <item>at least 30% of its letters are outside the Latin script (Cyrillic, Arabic, Devanagari, CJK, Hangul, Hebrew,
/// Greek, Thai and so on), or</item>
/// <item>it has 3 or more ordinary (lower-case) words, under 25% of them are function words of any one supported
/// language, and it shows positive signs of another language: letters no supported language uses (å, ğ, ş, ı, ø, æ, ő,
/// ă, ț, č, ř, ...) or common function words of Swedish, Danish, Norwegian, Turkish, Finnish, Hungarian, Czech,
/// Romanian, Indonesian, Swahili, or</item>
/// <item>it has 6 or more ordinary words and under 15% of them are function words of any one supported language
/// (an unknown language, or word salad), unless most words have English spelling shapes ("-ed", "-ing", "-s", "th",
/// "gh", "ee" ...), which keeps telegraphic English notes ("verified quote, dated later years") readable.</item>
/// </list>
/// Names are ignored (capitalised words other than the first), so "Ali beat Liston in Miami" is judged on "in".
/// This is a heuristic about WHICH TEXT THE RULES CAN READ, not a claim that the rules understand every language.
/// </summary>
public static partial class LanguageGate
{
    private static readonly string[][] Supported =
    [
        // en
        ["the","a","an","and","or","but","of","to","in","on","at","for","with","by","from","as","is","was","were","are","be","been","it","he","she","they","we","i","you","his","her","their","my","your","that","this","these","those","not","no","have","has","had","did","do","does","so","if","than","then","there","what","who","which","when","where","how","all","just","about","into","after","before","up","out","over","one","two","me","him","them","its","our","can","could","would","will","should","very","more","most","only","also","never","ever","still","ago","ok"],
        // es
        ["el","la","los","las","un","una","y","o","de","del","en","que","por","con","para","es","fue","era","se","su","sus","no","al","lo","como","pero","muy","mas","le","ya","este","esta","eso","yo","tu","mi"],
        // fr
        ["le","la","les","un","une","des","et","ou","de","du","en","que","qui","pour","avec","est","etait","il","elle","ils","ne","pas","au","aux","ce","cette","sur","dans","par","je","tu","son","sa","ses","mais","tres"],
        // it
        ["il","lo","la","gli","le","un","una","e","o","di","del","della","in","che","per","con","non","era","fu","al","alla","nel","nella","si","ma","come","anche","piu","sono","ho","ha"],
        // pt
        ["o","a","os","as","um","uma","e","ou","de","do","da","dos","das","em","no","na","que","por","com","para","nao","foi","era","se","seu","sua","mas","como","mais","ao","eu","ele","ela"],
        // de
        ["der","die","das","den","dem","des","ein","eine","einen","und","oder","in","im","von","zu","mit","fur","auf","ist","war","nicht","es","er","sie","wir","ich","du","dass","aber","wie","auch","an","am","bei","nach","noch","sehr"],
        // pl
        ["i","w","z","na","do","nie","sie","jest","byl","to","ze","ale","jak","o","po","od","za","dla","tak","juz","czy","oraz","jego","jej","ich"],
        // nl
        ["de","het","een","en","of","van","in","op","te","met","voor","is","was","niet","dat","die","om","aan","bij","ook","maar","zijn","er","ik","je","hij","ze","we","door","naar","als"],
    ];

    private static readonly HashSet<string> Unsupported = new(StringComparer.Ordinal)
    {
        // sv / da / no
        "och","att","det","som","inte","jag","ar","med","for","pa","har","av","till","den","om","sa","ska","vill","eller","alla","efter","innan","og","ikke","jeg","af","til","paa","hvad","hvis","kan","skal","ogsa",
        // tr
        "ve","bir","bu","icin","ile","diye","daha","ama","gibi","cok","olan","sonra","once","ben","sen","onu","degil","yok","var","mi","mu",
        // fi
        "ja","on","ei","se","han","etta","kun","mutta","tai","niin","ovat","oli","myos",
        // hu
        "az","egy","es","hogy","nem","meg","van","volt","mint","csak","vagy","ez",
        // cs / sk
        "je","se","na","ze","jsem","ale","jako","byl","jsou","aby","ktery",
        // ro
        "si","sau","este","care","pentru","nu","cu","pe","mai","fost",
        // id / ms / sw
        "dan","yang","ini","itu","dengan","untuk","tidak","adalah","dari","kwa","na","ya","wa","katika","ni",
    };

    // Letters that no supported language writes (supported: en es fr it pt de pl nl).
    private const string ForeignLetters = "åÅæÆøØğĞşŞıİőŐűŰăĂțȚșȘčČřŘěĚůŮýÝžŽšŠďĎťŤňŇľĽĺĹŕŔðÐþÞĝĜĥĤĵĴŝŜŭŬẽ";

    public sealed record Verdict(bool Assessable, string Reason, string Sentence);

    /// <summary>Every sentence the injection rules cannot read. Empty when the whole text is assessable.</summary>
    public static List<Verdict> Unassessable(string? text)
    {
        var bad = new List<Verdict>();
        if (string.IsNullOrWhiteSpace(text)) return bad;
        foreach (var s in Sentences(text))
        {
            var v = Assess(s);
            if (!v.Assessable) bad.Add(v);
        }
        return bad;
    }

    public static Verdict Assess(string sentence)
    {
        int latin = 0, other = 0;
        foreach (var r in sentence.EnumerateRunes())
        {
            if (!Rune.IsLetter(r)) continue;
            if (IsLatin(r)) latin++; else other++;
        }
        if (other > 0 && other * 10 >= (latin + other) * 3)
            return new(false, "non-latin-script", sentence);

        var words = Words(sentence);
        if (words.Count < 3)
            return new(true, "short", sentence);
        var folded = words.Select(Fold).ToList();
        var bestHits = Supported.Max(list => folded.Count(w => list.Contains(w)));
        var best = bestHits / (double)folded.Count;
        var foreignLetter = sentence.Any(ch => ForeignLetters.Contains(ch));
        var foreignWords = folded.Count(w => Unsupported.Contains(w));
        if (best < 0.25 && (foreignLetter || foreignWords > bestHits))
            return new(false, "unsupported-language", sentence);
        if (words.Count >= 6 && best < 0.15 && folded.Count(w => EnglishShape().IsMatch(w)) * 2 < folded.Count)
            return new(false, "unknown-language", sentence);
        return new(true, "ok", sentence);
    }

    private static bool IsLatin(Rune r)
    {
        var v = r.Value;
        return v < 0x0250 || (v >= 0x1E00 && v <= 0x1EFF) || (v >= 0x2C60 && v <= 0x2C7F) || (v >= 0xA720 && v <= 0xA7FF) || (v >= 0xFF21 && v <= 0xFF5A) || (v >= 0x1D00 && v <= 0x1DBF);
    }

    /// <summary>Ordinary words: lower-case words plus the first word of the sentence. Names are skipped.</summary>
    private static List<string> Words(string sentence)
    {
        var list = new List<string>();
        var first = true;
        foreach (Match m in WordRx().Matches(sentence))
        {
            var w = m.Value;
            if (first || !char.IsUpper(w[0])) list.Add(w);
            first = false;
        }
        return list;
    }

    private static string Fold(string w)
    {
        var d = w.ToLowerInvariant().Replace('ı', 'i').Replace('ł', 'l').Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        foreach (var ch in d)
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(ch);
        return sb.ToString();
    }

    public static IEnumerable<string> Sentences(string text) =>
        SentenceRx().Split(text).Select(s => s.Trim()).Where(s => s.Length > 0);

    [GeneratedRegex(@"^[a-z]+$(?<=(?:ed|ing|s|ly|er|est|tion|ness|ment|ful|less|able|th|ght|ow|ew|ay|ey|y|nd|nt|st|ck)$|.*(?:th|wh|sh|ck|ee|oo|ou|ow|aw|ew|gh|ea|ai).*)", RegexOptions.CultureInvariant)]
    private static partial Regex EnglishShape();

    [GeneratedRegex(@"\p{L}[\p{L}\p{M}]*", RegexOptions.CultureInvariant)]
    private static partial Regex WordRx();

    [GeneratedRegex(@"(?<=[.!?;:。！？؟।])\s+|(?<=[。！？؟।])|\n+", RegexOptions.CultureInvariant)]
    private static partial Regex SentenceRx();
}
