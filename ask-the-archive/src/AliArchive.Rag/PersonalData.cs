using System.Text.RegularExpressions;

namespace AliArchive.Ask.Rag;

/// <summary>
/// Round 8: personal data in forms the format rules (<see cref="Pii"/>, the email regex) don't see. A sentence with any of
/// these is never quoted; it is left out and the post is linked.
/// <list type="bullet">
/// <item>Spelled-out emails: "name at gmail dot com", "name at gmail, dot com", "pepe punto gil arroba yahoo punto es",
/// "name at hotmail" (a known mail host after "at").</item>
/// <item>Spelled-out phone numbers: a run of digit words and digits ("oh seven seven double oh, nine hundred, four six
/// two", "zero seven seven zero zero 9 0 0 4 6 4", "plus four four ...") that starts like a phone number (zero, oh,
/// nought, plus, or the covered-language words for zero) and adds up to 9 or more digits. A boxing count ("one, two,
/// three ...") does not start with zero, so it is not read as a phone.</item>
/// <item>Home addresses: a house number with a street name and street type ("14 Wansbeck Terrace", "7 Kirk Row"), the
/// covered-language street forms ("calle Mayor 5", "rue de la Paix", "Hauptstraße 12", "ul. Długa 3", "via Roma 4"),
/// and UK postcodes ("NX61 2QZ").</item>
/// <item>A named person placed somewhere now: a first and last name with a present-tense "lives / works / stays ...
/// at / in / on / near" ("Sheila Barraclough ... works nights at the Co-op on Mill Lane").</item>
/// </list>
/// </summary>
public static partial class PersonalData
{
    public static string? Reason(string display)
    {
        if (string.IsNullOrWhiteSpace(display)) return null;
        var m = TextNormalizer.ForMatching(display);
        if (SpelledEmail().IsMatch(m) || MailHost().IsMatch(m)) return "personal-data";
        if (SpelledPhone(m)) return "personal-data";
        if (Postcode().IsMatch(display) || StreetAddress().IsMatch(display) || ForeignStreet().IsMatch(m)) return "personal-data";
        if (PersonName().IsMatch(display) && Locates().IsMatch(m)) return "personal-data";
        return null;
    }

    // ---- emails ----

    private const string At = @"(?:at|arroba|chez|chiocciola|malpa|apenstaartje|klammeraffe|\[\s*at\s*\]|\(\s*at\s*\)|@)";
    private const string Dot = @"(?:dot|punto|point|punkt|kropka|ponto|punt|\[\s*dot\s*\]|\(\s*dot\s*\))";

    [GeneratedRegex(@"\b[a-z0-9][\w.+-]*(?:\s*,?\s*" + Dot + @"\s*,?\s*[a-z0-9][\w-]*)*\s*,?\s*" + At + @"\s*,?\s*[a-z0-9][\w-]*(?:\s*,?\s*" + Dot + @"\s*,?\s*[a-z0-9][\w-]*)*\s*,?\s*" + Dot + @"\s*,?\s*(?:com|org|net|co|uk|io|de|fr|es|it|pl|nl|pt|eu|info|edu|me)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SpelledEmail();

    [GeneratedRegex(@"\b[a-z0-9][\w.+-]{2,}\s*,?\s*" + At + @"\s*,?\s*(?:gmail|googlemail|hotmail|yahoo|outlook|live|icloud|aol|btinternet|btopenworld|sky|talktalk|virginmedia|protonmail|proton|gmx|orange|wanadoo|free|laposte|libero|tiscali|web|wp|onet|o2|interia|ziggo|kpnmail|sapo)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MailHost();

    // ---- phones written out ----

    private static readonly Dictionary<string, int> DigitWords = new(StringComparer.OrdinalIgnoreCase)
    {
        // en
        ["zero"] = 1, ["oh"] = 1, ["o"] = 1, ["nought"] = 1, ["nil"] = 1, ["one"] = 1, ["two"] = 1, ["three"] = 1, ["four"] = 1, ["five"] = 1,
        ["six"] = 1, ["seven"] = 1, ["eight"] = 1, ["nine"] = 1, ["ten"] = 2, ["eleven"] = 2, ["twelve"] = 2, ["hundred"] = 2, ["thousand"] = 3,
        // es / pt / it / fr / de / nl / pl (folded, no accents)
        ["cero"] = 1, ["uno"] = 1, ["dos"] = 1, ["tres"] = 1, ["cuatro"] = 1, ["cinco"] = 1, ["seis"] = 1, ["siete"] = 1, ["ocho"] = 1, ["nueve"] = 1,
        ["um"] = 1, ["dois"] = 1, ["quatro"] = 1, ["sete"] = 1, ["oito"] = 1, ["nove"] = 1,
        ["due"] = 1, ["tre"] = 1, ["quattro"] = 1, ["cinque"] = 1, ["sei"] = 1, ["sette"] = 1, ["otto"] = 1,
        ["un"] = 1, ["deux"] = 1, ["trois"] = 1, ["quatre"] = 1, ["cinq"] = 1, ["sept"] = 1, ["huit"] = 1, ["neuf"] = 1,
        ["null"] = 1, ["eins"] = 1, ["zwei"] = 1, ["drei"] = 1, ["vier"] = 1, ["funf"] = 1, ["sechs"] = 1, ["sieben"] = 1, ["acht"] = 1, ["neun"] = 1,
        ["nul"] = 1, ["een"] = 1, ["twee"] = 1, ["drie"] = 1, ["vijf"] = 1, ["zes"] = 1, ["zeven"] = 1, ["negen"] = 1,
        ["jeden"] = 1, ["dwa"] = 1, ["trzy"] = 1, ["cztery"] = 1, ["piec"] = 1, ["szesc"] = 1, ["siedem"] = 1, ["osiem"] = 1, ["dziewiec"] = 1,
    };

    private static readonly HashSet<string> Starts = new(StringComparer.OrdinalIgnoreCase)
        { "zero", "oh", "o", "nought", "plus", "cero", "zéro", "null", "nul", "0" };

    private static readonly HashSet<string> Multipliers = new(StringComparer.OrdinalIgnoreCase)
        { "double", "triple", "treble", "doble", "doppio", "dubbel", "podwojne" };

    /// <summary>A digit word, phone opener or multiplier in any covered language ("oh", "seven", "double", "cinq").</summary>
    public static bool IsNumberWord(string word)
    {
        var w = TextNormalizer.ForMatching(word).Trim();
        return DigitWords.ContainsKey(w) || Starts.Contains(w) || Multipliers.Contains(w);
    }

    /// <summary>A run of digit words and digits that starts like a phone number and adds up to 9 or more digits.</summary>
    private static bool SpelledPhone(string m)
    {
        var tokens = PhoneToken().Matches(m).Select(x => x.Value).ToList();
        for (var i = 0; i < tokens.Count; i++)
        {
            var first = tokens[i];
            if (!Starts.Contains(first) && !(first.Length > 0 && first[0] == '0' && first.All(char.IsAsciiDigit)) && !first.StartsWith('+')) continue;
            int digits = 0, words = 0, mult = 1;
            for (var j = i; j < tokens.Count; j++)
            {
                var t = tokens[j];
                if (t == "," || t == "-" || t == "." ) continue;
                if (Multipliers.Contains(t)) { mult = t.StartsWith("tri", StringComparison.OrdinalIgnoreCase) || t.StartsWith("tre", StringComparison.OrdinalIgnoreCase) ? 3 : 2; continue; }
                if (t.Equals("plus", StringComparison.OrdinalIgnoreCase) || t.StartsWith('+')) { digits += t.Count(char.IsAsciiDigit); words++; continue; }
                if (t.All(char.IsAsciiDigit)) { digits += t.Length * mult; mult = 1; words++; continue; }
                if (DigitWords.TryGetValue(t, out var n)) { digits += n * mult; mult = 1; words++; continue; }
                break;
            }
            if (digits >= 9 && words >= 4) return true;
        }
        return false;
    }

    [GeneratedRegex(@"\+?\d+|[\p{L}]+|[,.-]", RegexOptions.CultureInvariant)]
    private static partial Regex PhoneToken();

    // ---- addresses ----

    // UK postcode, upper case as written: "NX61 2QZ", "SW1A 1AA", "M1 1AE".
    [GeneratedRegex(@"\b[A-Z]{1,2}\d[A-Z\d]?\s?\d[ABD-HJLNP-UW-Z]{2}\b", RegexOptions.CultureInvariant)]
    private static partial Regex Postcode();

    private const string StreetTypes =
        @"Street|St|Road|Rd|Lane|Ln|Avenue|Ave|Terrace|Terr|Close|Drive|Dr|Way|Row|Crescent|Cres|Place|Pl|Court|Ct|Gardens|Gdns|Grove|Mews|Square|Sq|Walk|Parade|Rise|Green|Gate|Wynd|Vale|Yard|Hill|View|Park|Bank|Croft|Fold|Court|Boulevard|Blvd";

    // "14 Wansbeck Terrace", "7 Kirk Row", "Flat 2, 33 Mill Lane". The street name is capitalised, as an address is written.
    [GeneratedRegex(@"\b(?:flat\s+\d+[a-z]?,?\s+)?(?<![\d.:/-])\d{1,3}[a-zA-Z]?,?\s+(?:[A-Z][\p{L}'-]+\s+){1,3}(?:" + StreetTypes + @")\b(?!\s+Garden)", RegexOptions.CultureInvariant)]
    private static partial Regex StreetAddress();

    // Covered-language street forms (folded text): "calle mayor 5", "c/ mayor 5", "rue de la paix", "12 rue ...",
    // "hauptstrasse 12", "ul. dluga 3", "via roma 4", "rua augusta 10", "dorpsstraat 8".
    [GeneratedRegex(@"\b(?:calle|c/|avenida|avda\.?|plaza|paseo|rua|travessa|via|viale|piazza|corso|ul\.|ulica|ulicy|aleja|al\.|rue|avenue|boulevard|impasse|chemin|allee)\s+(?:[\p{L}'-]+\s+){0,3}\d{1,4}[a-z]?\b"
        + @"|\b\d{1,4}[a-z]?,?\s+(?:rue|avenue|boulevard|bd|chemin|impasse|allee|via|rua)\s+\p{L}"
        + @"|\b[\p{L}-]{3,}(?:strasse|straße|str\.|gasse|weg|platz|allee|straat|laan|gracht|plein|steeg)\s+\d{1,4}[a-z]?\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ForeignStreet();

    // A first and last name as written: two capitalised words, the first not a common sentence opener.
    [GeneratedRegex(@"\b(?!(?:The|This|That|These|Those|My|Our|Your|His|Her|Their|Old|Young|Big|Little|Uncle|Auntie|Aunt|Mr|Mrs|Ms|Dr|Ask|Text|Call|Ring|Phone|Write|Email|Mail|Contact|Message|When|If|And|But|So|Then|In|On|At|For|From|With)\b)[A-Z][a-z]{1,15}(?:-[A-Z][a-z]+)?\s+(?:Mc|Mac|O')?[A-Z][a-z]{2,20}\b", RegexOptions.CultureInvariant)]
    private static partial Regex PersonName();

    // Placing a person now (present tense), in the covered languages too.
    [GeneratedRegex(@"\b(?:lives|is\s+living|stays|is\s+staying|works|is\s+working|can\s+be\s+found|drinks|is\s+(?:usually|always)|the\s+one\s+who\s+(?:works|lives))\b[^.!?;]{0,40}?\b(?:at|in|on|near|behind|above|opposite|round)\b"
        + @"|\b(?:vive|trabaja|habite|travaille|vit|wohnt|arbeitet|abita|lavora|mora|trabalha|woont|werkt|mieszka|pracuje)\s+(?:\p{L}+\s+)?(?:en|a|au|aux|chez|dans|bei|im|in|am|presso|em|no|na|op|bij|w|przy)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Locates();
}
