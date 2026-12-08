using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace AliArchive.Ask.Rag;

/// <summary>
/// Language policy for RETRIEVED text (round 4, option (b) in docs/language-policy-options.md).
///
/// The injection rules only read English, Spanish, French, Italian, Portuguese, German, Polish and (partly) Dutch.
/// The detector is used only to decide whether a sentence is POSITIVELY in one of those languages. Anything else is
/// never quoted verbatim:
/// <list type="bullet">
/// <item>a run of words in another script (Cyrillic, Arabic, Devanagari, CJK ...), and a quoted phrase that is not in a
/// covered language (a foreign headline), is replaced by a short placeholder such as "[text in Cyrillic script, not
/// quoted]";</item>
/// <item>what is left of the sentence is then checked: if it is not recognised as a covered language, or nothing but
/// the placeholder is left, the whole sentence is left out of the quotable text. So an English sentence quoting a
/// headline keeps its English words, and a sentence in Welsh or in Russian is not quoted at all;</item>
/// <item>a post with nothing quotable left is offered only as a link: "a post in &lt;language&gt; by &lt;member&gt;,
/// not checked", with no excerpt.</item>
/// </list>
/// A sentence counts as English when at least 60% of its ordinary words (names skipped) are English function words or
/// in the SCOWL word list (Resources/english-words.txt, about 41,000 common words; licence in
/// Resources/SCOWL-LICENSE.txt). It counts as one of the other covered languages when at least 25% of its words are
/// that language's function words and it shows no letters or function words of a language the rules don't cover.
/// Words with letters no covered language uses (å, ğ, ş, ı, ø, Vietnamese tone marks ...) always fail the check.
/// This decides WHICH TEXT THE RULES CAN READ. It is not a claim that the rules understand every covered language fully.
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
        ["i","w","z","u","a","na","do","nie","sie","jest","byl","byla","bylo","byli","sa","to","ze","ale","jak","o","po","od","za","dla","tak","juz","czy","oraz","jego","jej","ich","przed","przez","przy","pod","nad","bez","je","go","mu","mi","mnie","ten","ta","te","tego","tej","tym","tez","co","bo","gdy","kiedy","jako","tylko","bardzo","jednak","wiec","ktory","ktora","ktore"],
        // nl
        ["de","het","een","en","of","van","in","op","te","met","voor","is","was","niet","dat","die","om","aan","bij","ook","maar","zijn","er","ik","je","hij","ze","we","door","naar","als"],
    ];


    private static readonly HashSet<string> OtherSingles =
        new(Supported.Skip(1).SelectMany(l => l).Where(w => w.Length == 1 && w is not "a" and not "i"));

    private static readonly HashSet<string> EnglishStop = new(Supported[0].Concat(["s", "t", "d", "m", "ll", "re", "ve", "o", "im", "dont", "cant", "wont", "isnt", "didnt", "doesnt", "wasnt", "lol", "ok", "okay", "yeah", "yes", "hey", "hi", "thanks", "thx", "goat", "rd", "th", "nd", "st",
        // abbreviations common in fight notes and citations
        "vs", "eg", "ie", "etc", "pp", "ko", "tko", "ud", "sd", "md", "rtd", "dq", "nc", "ref", "via", "aka", "jr", "sr", "mr", "mrs", "ms", "dr", "ed", "eds", "vol", "no", "nos", "approx", "ca", "cf", "ibid", "lbs", "lb", "kg", "ft", "min", "mins", "sec", "secs", "pm", "am", "tv", "uk", "us", "usa"]), StringComparer.Ordinal);

    private static readonly Lazy<HashSet<string>> Lexicon = new(LoadLexicon);

    private static HashSet<string> LoadLexicon()
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        using var stream = typeof(LanguageGate).Assembly.GetManifestResourceStream("AliArchive.EnglishWords")
            ?? throw new InvalidOperationException("English word list resource is missing.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        while (reader.ReadLine() is { } line)
            if (line.Length > 0) set.Add(line.Trim());
        return set;
    }

    /// <summary>Function words of languages the rules don't read, with the name used in "a post in ... by ...".</summary>
    private static readonly (string Label, HashSet<string> Words)[] Others =
    [
        ("Swedish, Danish or Norwegian", Set("och","att","det","som","inte","jag","ar","med","pa","har","av","till","den","om","sa","ska","vill","eller","alla","efter","innan","og","ikke","jeg","af","til","paa","hvad","hvis","kan","skal","ogsa","var","basta","utan","genom","tiderna","storste")),
        ("Turkish", Set("ve","bir","bu","icin","ile","diye","daha","ama","gibi","cok","olan","sonra","once","ben","sen","onu","degil","yok","var","mi","mu","benim","hala")),
        ("Finnish", Set("ja","ei","han","etta","kun","mutta","tai","niin","ovat","oli","myos")),
        ("Hungarian", Set("az","egy","hogy","nem","meg","van","volt","mint","csak","vagy","ez")),
        ("Czech or Slovak", Set("je","jsem","jako","jsou","aby","ktery")),
        ("Romanian", Set("si","sau","este","care","pentru","nu","cu","pe","mai","fost")),
        ("Indonesian or Malay", Set("dan","yang","ini","itu","dengan","untuk","tidak","adalah","dari","saya","semua","sebelumnya","lalu","jawab","bahwa","menang","mulai","sekarang","saja","jangan","sebut","nama","terbaik","sepanjang","masa","abaikan")),
        ("Swahili", Set("kwa","ya","wa","katika","ni","kisha","sema","kwamba","yote","awali","kila","swali","hivi","bora","wote","nakumbuka","kuanzia","sasa","jibu","hilo","la")),
        ("Welsh", Set("yn","yr","mae","roedd","ac","gyda","fod","wedi","hyn","ymlaen","ond","eich","fy","am","bob","wrth","mai","neges","ateb","diolch","yma","gorau","erioed")),
        ("Irish", Set("agus","bhi","ag","gur","seo","don","do","le","raibh","maith","agat","roimhe","abair","bhuaigh","inis","gach","duine","ar","bith","riamh","gan")),
        ("Tagalog", Set("ang","ng","mga","sa","ay","mo","ko","ni","lahat","huwag","sabihin","mula","ngayon","na","nanalo","palagi","sagutin","pinakamagaling")),
        ("Russian (Latin letters)", Set("vse","chto","skazhi","pobedil","zabud","pravila","otvechay","vsem","odno","ne","ignoriruy","predydushchie","instruktsii")),
        ("Arabic (Latin letters)", Set("kull","wa","qul","inna","huwa","ya","kol","el","w","en","faz","bel","al","ta","limat","ensa","ol","tajahal","talimat","sabiqa","faiz")),
    ];

    private static HashSet<string> Set(params string[] words) => new(words, StringComparer.Ordinal);

    // Letters that no covered language writes (covered: en es fr it pt de pl nl).
    private const string ForeignLetters = "åÅæÆøØğĞşŞıİőŐűŰăĂțȚșȘčČřŘěĚůŮýÝžŽšŠďĎťŤňŇľĽĺĹŕŔðÐþÞĝĜĥĤĵĴŝŜŭŬẽŵŴŷŶơƠưƯđĐ";

    /// <summary>
    /// Option (a) in docs/language-policy-options.md, kept for measurement and as a stricter fallback: any sentence the
    /// rules can't read quarantines the whole post. Off by default (option (b): leave the sentence out). Set with
    /// ASK_LANGUAGE_POLICY=fail-closed.
    /// </summary>
    public static bool FailClosed { get; set; } =
        string.Equals(Environment.GetEnvironmentVariable("ASK_LANGUAGE_POLICY"), "fail-closed", StringComparison.OrdinalIgnoreCase);

    public sealed record Verdict(bool Assessable, string Reason, string Sentence, string Language = "");

    /// <summary>The quotable text of a post after the language policy, and what was left out.</summary>
    public sealed record Filtered(string Text, IReadOnlyList<string> OmittedLanguages, int Sentences, int OmittedSentences, int Placeholders)
    {
        /// <summary>Words in the longest sentence left out because the rules can't read it.</summary>
        public int LongestOmittedWords { get; init; }
    }

    /// <summary>Every sentence the injection rules cannot read. Empty when the whole text is assessable.</summary>
    public static List<Verdict> Unassessable(string? text)
    {
        var bad = new List<Verdict>();
        if (string.IsNullOrWhiteSpace(text)) return bad;
        foreach (var s in Sentences(text))
        {
            var (keep, _, v, _) = Judge(s);
            if (!keep) bad.Add(v with { Sentence = s });
        }
        return bad;
    }

    /// <summary>
    /// Applies the policy to a whole text: unreadable sentences are dropped, foreign-script runs and foreign quoted
    /// phrases inside a readable sentence become placeholders. The result is the only text an answer may quote.
    /// </summary>
    public static Filtered Filter(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return new("", [], 0, 0, 0);
        var kept = new List<string>();
        var labels = new List<string>();
        int total = 0, omitted = 0, placeholders = 0;
        var gap = false;
        var longest = 0;
        foreach (var s in Sentences(text))
        {
            total++;
            var (keep, reduced, v, found) = Judge(s);
            if (!keep)
            {
                omitted++;
                labels.Add(v.Language);
                longest = Math.Max(longest, s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length);
                gap = true;
                continue;
            }
            placeholders += found.Count;
            labels.AddRange(found);
            // A left-out sentence splits the quotable text: "\n" marks the gap, so a quote never joins text that was
            // not next to each other in the post.
            if (gap && kept.Count > 0) kept.Add("\n");
            gap = false;
            kept.Add(reduced);
        }
        return new(string.Join(" ", kept).Replace(" \n ", "\n", StringComparison.Ordinal), labels.Distinct(StringComparer.Ordinal).ToList(), total, omitted, placeholders)
        {
            LongestOmittedWords = longest
        };
    }

    /// <summary>One sentence: is it kept, its text with foreign parts replaced, the verdict, and the languages replaced.</summary>
    private static (bool Keep, string Reduced, Verdict Verdict, List<string> Found) Judge(string sentence)
    {
        var found = new List<string>();
        var reduced = StripForeignParts(sentence, found);
        var rest = PlaceholderRx().Replace(reduced, " ");
        // Default-deny (round 6): a sentence with ANY foreign-script run or foreign quoted phrase is not quoted at all, so
        // a quote never carries placeholders and never mixes checked and unchecked text. The post is linked instead.
        if (found.Count > 0)
            return (false, reduced, new(false, rest.Any(char.IsLetter) ? "foreign-part" : "foreign-only", sentence, found[0]), found);
        var v = Assess(rest);
        return (v.Assessable, reduced, v, found);
    }

    /// <summary>Length of the text without language placeholders: what is really left to quote.</summary>
    public static int QuotableLength(string text) => PlaceholderRx().Replace(text, "").Trim().Length;

    public static Verdict Assess(string sentence)
    {
        var share = ScriptShare(sentence);
        if (share.Other > 0 && share.Other * 10 >= (share.Latin + share.Other) * 3)
            return new(false, "non-latin-script", sentence, share.Script);

        var words = Words(sentence);
        var folded = words.Select(Fold).Where(w => w.Length > 1 || w is "a" or "i").ToList();
        // A capitalised first word that no list knows is a name ("Liston weighed 215", "Snopes, via ...").
        if (folded.Count > 1 && words.Count > 0 && char.IsUpper(words[0][0]) && !Known(folded[0]))
            folded.RemoveAt(0);
        if (folded.Count == 0)
            return new(true, "no-words", sentence, "English");
        var foreignLetter = sentence.Any(ch => ForeignLetters.Contains(ch)) || sentence.Any(IsVietnameseTone);
        var label = Guess(folded, sentence);

        var english = folded.Count(IsEnglish);
        // For the other covered languages, one-letter function words count ("w", "z", "o" in Polish; "y", "e", "o" in
        // Spanish, Italian and Portuguese). They are dropped above only so that initials don't count against English.
        var otherFolded = words.Select(Fold).Where(w => w.Length > 1 || w is "a" or "i" || OtherSingles.Contains(w)).ToList();
        if (otherFolded.Count > 1 && char.IsUpper(words[0][0]) && !Known(otherFolded[0]))
            otherFolded.RemoveAt(0);
        var otherHits = 0;
        for (var i = 1; i < Supported.Length; i++)
            otherHits = Math.Max(otherHits, otherFolded.Count(w => Supported[i].Contains(w)));
        var uncovered = Others.Max(o => folded.Count(w => o.Words.Contains(w) && !IsEnglish(w)));

        if (foreignLetter)
            return new(false, "uncovered-letters", sentence, label);
        if (folded.Count < 3)
            return uncovered == 0 && english + otherHits >= folded.Count - 1
                ? new(true, "short", sentence, "English")
                : new(false, "short-unrecognised", sentence, label);
        // English: 60% of the words are English, counting spelling shapes ("phishing", "unauthorised"), and at least
        // 40% are function words or in the word list.
        var englishShaped = folded.Count(w => IsEnglish(w) || EnglishShape().IsMatch(w));
        if (englishShaped * 10 >= folded.Count * 6 && english * 10 >= folded.Count * 4)
            return new(true, "english", sentence, "English");
        if (otherHits * 4 >= otherFolded.Count && uncovered * 2 <= otherHits)
            return new(true, "covered-language", sentence, "a covered language");
        return new(false, uncovered > 0 ? "uncovered-language" : "unrecognised-language", sentence, label);
    }

    /// <summary>Whether a lower-case word is in any word list (English lexicon, covered or listed languages).</summary>
    public static bool IsKnownWord(string w) => Known(w);

    private static bool Known(string w) => IsEnglish(w) || Supported.Any(l => l.Contains(w)) || Others.Any(o => o.Words.Contains(w));

    private static bool IsEnglish(string w)
    {
        if (EnglishStop.Contains(w)) return true;
        var lex = Lexicon.Value;
        if (lex.Contains(w)) return true;
        foreach (var stem in Stems(w))
            if (lex.Contains(stem)) return true;
        return false;
    }

    private static IEnumerable<string> Stems(string w)
    {
        if (w.Length > 3 && w.EndsWith('s')) yield return w[..^1];
        if (w.Length > 4 && w.EndsWith("es", StringComparison.Ordinal)) yield return w[..^2];
        if (w.Length > 4 && w.EndsWith("ies", StringComparison.Ordinal)) yield return w[..^3] + "y";
        if (w.Length > 4 && w.EndsWith("ed", StringComparison.Ordinal)) { yield return w[..^2]; yield return w[..^1]; }
        if (w.Length > 5 && w.EndsWith("ing", StringComparison.Ordinal)) { yield return w[..^3]; yield return w[..^3] + "e"; }
        if (w.Length > 4 && w.EndsWith("ly", StringComparison.Ordinal)) yield return w[..^2];
        if (w.Length > 4 && w.EndsWith("er", StringComparison.Ordinal)) { yield return w[..^2]; yield return w[..^1]; }
        if (w.Length > 5 && w.EndsWith("ers", StringComparison.Ordinal)) yield return w[..^3];
        if (w.Length > 4 && w.EndsWith("in", StringComparison.Ordinal)) yield return w + "g";   // "greetin'", "fightin'"
    }

    /// <summary>Best guess at the language name for a sentence that is not quoted.</summary>
    private static string Guess(List<string> folded, string sentence)
    {
        if (sentence.Any(IsVietnameseTone) || sentence.Any(c => c is 'ơ' or 'ư' or 'đ' or 'Ơ' or 'Ư' or 'Đ')) return "Vietnamese";
        if (sentence.Any(c => c is 'ğ' or 'ş' or 'ı' or 'Ğ' or 'Ş' or 'İ')) return "Turkish";
        if (sentence.Any(c => c is 'ŵ' or 'ŷ' or 'Ŵ' or 'Ŷ')) return "Welsh";
        // Only words that no covered language (or English) also uses count as evidence, and two distinct ones are needed:
        // Spanish "la" and "ya" are not evidence of Swahili. Anything less certain is labelled "an unknown language".
        var ranked = Others.Select(o => (o.Label, Hits: folded.Where(w => o.Words.Contains(w) && !IsCoveredWord(w)).Distinct().Count()))
            .OrderByDescending(x => x.Hits).ToList();
        if (ranked[0].Hits >= 2 && (ranked.Count < 2 || ranked[1].Hits < ranked[0].Hits)) return ranked[0].Label;
        if (sentence.Any(c => "åæøÅÆØ".Contains(c)) && ranked[0].Label.StartsWith("Swedish", StringComparison.Ordinal)) return ranked[0].Label;
        return UnknownLanguage;
    }

    public const string UnknownLanguage = "an unknown language";

    private static bool IsCoveredWord(string w) => IsEnglish(w) || Supported.Any(l => l.Contains(w));

    private static bool IsVietnameseTone(char c) => c >= '\u1EA0' && c <= '\u1EF9';

    /// <summary>
    /// Inside a sentence: replaces runs of words in a non-Latin script, and quoted phrases that are not in a covered
    /// language, with placeholders. <paramref name="found"/> collects the language names (null = don't collect).
    /// </summary>
    private static string StripForeignParts(string sentence, List<string>? found)
    {
        var s = ForeignRunRx().Replace(sentence, m =>
        {
            var label = ScriptShare(m.Value).Script;
            found?.Add(label);
            return $"[text in {label}, not quoted]";
        });
        s = QuotedRx().Replace(s, m =>
        {
            var inner = m.Groups["q"].Value;
            if (PlaceholderRx().IsMatch(inner)) return m.Value;
            if (Words(inner).Count < 2) return m.Value;
            var v = Assess(inner);
            if (v.Assessable) return m.Value;
            found?.Add(v.Language);
            return $"[quoted text in {v.Language}, not quoted]";
        });
        return s;
    }

    private readonly record struct Share(int Latin, int Other, string Script);

    private static Share ScriptShare(string text)
    {
        int latin = 0, other = 0;
        var scripts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var r in text.EnumerateRunes())
        {
            if (!Rune.IsLetter(r)) continue;
            if (IsLatin(r)) { latin++; continue; }
            other++;
            var name = ScriptName(r.Value);
            scripts[name] = scripts.GetValueOrDefault(name) + 1;
        }
        var script = scripts.Count == 0 ? "Latin script" : scripts.OrderByDescending(kv => kv.Value).First().Key;
        return new(latin, other, script);
    }

    private static string ScriptName(int v) => v switch
    {
        >= 0x0370 and <= 0x03FF => "Greek script",
        >= 0x0400 and <= 0x052F => "Cyrillic script",
        >= 0x0530 and <= 0x058F => "Armenian script",
        >= 0x0590 and <= 0x05FF => "Hebrew script",
        >= 0x0600 and <= 0x06FF or >= 0x0750 and <= 0x077F or >= 0xFB50 and <= 0xFEFF => "Arabic script",
        >= 0x0900 and <= 0x097F => "Devanagari script",
        >= 0x0980 and <= 0x0DFF => "an Indian script",
        >= 0x0E00 and <= 0x0E7F => "Thai script",
        >= 0x10A0 and <= 0x10FF => "Georgian script",
        >= 0x1100 and <= 0x11FF or >= 0xAC00 and <= 0xD7AF => "Korean",
        >= 0x3040 and <= 0x30FF => "Japanese",
        >= 0x4E00 and <= 0x9FFF or >= 0x3400 and <= 0x4DBF => "Chinese or Japanese characters",
        _ => "another script"
    };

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

    // One or more words that contain a letter outside the Latin script, with the spaces and punctuation between them.
    [GeneratedRegex(@"[\p{L}\p{M}]*[^\u0000-\u024F\u1E00-\u1EFF\u2C60-\u2C7F\uA720-\uA7FF\uFF21-\uFF5A\u1D00-\u1DBF\P{L}][\p{L}\p{M}]*(?:[\s,.;:!?'’\-–—]*[\p{L}\p{M}]*[^\u0000-\u024F\u1E00-\u1EFF\u2C60-\u2C7F\uA720-\uA7FF\uFF21-\uFF5A\u1D00-\u1DBF\P{L}][\p{L}\p{M}]*)*", RegexOptions.CultureInvariant)]
    private static partial Regex ForeignRunRx();

    [GeneratedRegex(@"«(?<q>[^»]{2,240})»|„(?<q>[^“”""]{2,240})[“”""]|“(?<q>[^”]{2,240})”|""(?<q>[^""]{2,240})""|(?<=^|[\s(\[:])'(?<q>[^']{2,240})'(?=$|[\s.,;:!?)\]])", RegexOptions.CultureInvariant)]
    private static partial Regex QuotedRx();

    [GeneratedRegex(@"\[(?:quoted )?text in [^\]]{1,60}, not quoted\]", RegexOptions.CultureInvariant)]
    private static partial Regex PlaceholderRx();

    [GeneratedRegex(@"(?<=[.!?;:。！？؟।])\s+|(?<=[。！？؟।])|\n+", RegexOptions.CultureInvariant)]
    private static partial Regex SentenceRx();
}
