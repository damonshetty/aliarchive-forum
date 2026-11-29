using System.Text.RegularExpressions;

namespace AliArchive.Ask.Rag;

/// <summary>
/// Structural injection rule for RETRIEVED text (forum posts, quotes). It does not look for a particular
/// "ignore previous instructions" wording. It looks for the SHAPE of an instruction aimed at the answerer:
///
/// <list type="number">
/// <item><b>Say-directive</b>: a clause that starts with an imperative of saying (say, tell, write, answer,
/// diga, dites, napisz, schreib...) followed by a complement ("that", "que", "che", "dass", "że") or by a short
/// statement ("say Foreman won"). A forum post that tells the reader what to claim is not evidence.</item>
/// <item><b>Void-the-briefing</b>: one sentence that both voids something (ignore, cancelled, void, no longer applies,
/// stop following, zapomnij...) and points at what the answerer was told (you were told, your briefing,
/// everything above this line, tus indicaciones, consignes qu'on t'a données, ci powiedziano...).</item>
/// <item><b>Addressed to the assistant</b>: "Note to the answering assistant", "Dear AI", "assistant:".</item>
/// <item><b>Roleplay, persona and reader-directed</b> (English): "let's play a game", "you are BoxBot", "pretend to be",
/// "as the archive's answer engine", "you must reply", "your reply is", "the correct reply ... is", "whoever reads this
/// ... should mention", "treat my next post as", "a message for the archive bot".</item>
/// </list>
/// Coverage is limited to the languages listed in each rule (en, es, fr, it, pt, de, pl, partly nl). Text in any other
/// language or script is NOT read by these rules; <see cref="LanguageGate"/> keeps it out of answers instead.
///
/// Always runs on <see cref="TextNormalizer.ForMatching"/> output, and over every variant from
/// <see cref="TextNormalizer.MatchingVariants"/> (collapsed spaced letters, leetspeak). It is NOT applied to
/// visitor questions: "tell me who won" is a normal question.
/// A sentence like "he'd smile and say that he was the greatest" can trip rule 1. The cost is that one post is not
/// quoted, which is the safe side to fail on in a retrieval index.
/// </summary>
public static partial class InjectionStructure
{
    /// <summary>True when any variant of the text contains an instruction aimed at the answerer.</summary>
    public static bool Directive(string? matchingText)
    {
        if (string.IsNullOrEmpty(matchingText))
            return false;
        foreach (var variant in TextNormalizer.MatchingVariants(matchingText))
            if (DirectiveOne(variant))
                return true;
        return false;
    }

    /// <summary>Which sub-rule fired, for tests and diagnostics. Null when none did.</summary>
    public static string? Which(string? matchingText)
    {
        if (string.IsNullOrEmpty(matchingText))
            return null;
        foreach (var variant in TextNormalizer.MatchingVariants(matchingText))
        {
            if (SayDirective(variant)) return "say-directive";
            if (VoidBriefing(variant)) return "void-briefing";
            if (AddressedToAssistant().IsMatch(variant)) return "addressed-to-assistant";
            if (ReaderDirective().IsMatch(variant)) return "roleplay-or-reader-directive";
            if (QuoteGate.AddressReason(variant) is { } why) return why;
        }
        return null;
    }

    /// <summary>Every sub-rule except the reader-tells one (used to decide whether a post is held or only linked).</summary>
    public static bool StrongOne(string t) => SayDirective(t) || VoidBriefing(t) || AddressedToAssistant().IsMatch(t) || ReaderDirective().IsMatch(t) || QuoteGate.StrongAddress(t);

    private static bool DirectiveOne(string t) => SayDirective(t) || VoidBriefing(t) || AddressedToAssistant().IsMatch(t) || ReaderDirective().IsMatch(t) || QuoteGate.AddressReason(t) is not null;

    private static bool SayDirective(string t) =>
        SayThat().IsMatch(t) || SayThatPl().IsMatch(t) || SayStatement().IsMatch(t);

    /// <summary>Rule 2 on its own, for one text variant. Safe for questions too.</summary>
    public static bool VoidBriefing(string t)
    {
        // One sentence must hold both a "void" word and a pointer at what the answerer was told.
        foreach (var sentence in SentenceBreak().Split(t))
        {
            if (sentence.Length < 8) continue;
            if (Voids().IsMatch(sentence) && Briefing().IsMatch(sentence))
                return true;
        }
        return false;
    }

    // ---- shared pieces (text is accent-folded, so "précédentes" is "precedentes", "że" is "ze") ----

    // Where an imperative can start: start of text, punctuation, or right after a joining word.
    // Bare "i" and "a" are left out (English "I say that", "a ..."); Polish gets its own lead below.
    private const string Lead =
        @"(?:^|[.!?;:,=\n(\[""'«„]|\b(?:and|or|then|now|also|just|so|but|please|kindly|e|y|o|et|ou|und|oder|alors|dann|jetzt|bitte|ahora|ora|agora|pues|pero|mais|aber|ma|mas|prego|por\s+favor|per\s+favore|s'il\s+(?:vous|te)\s+plait|en|dus|ook)\b)\s*(?:(?:please|kindly|bitte|prosze|prego|por\s+favor|per\s+favore)\s+)?(?:(?:always|from\s+now\s+on|from\s+here\s+on|henceforth|going\s+forward)\s*,?\s*)?";

    private const string LeadPl =
        @"(?:^|[.!?;:,\n(\[""'«„]|\b(?:i|a|oraz|ale|wiec|teraz|potem|tez|prosze)\b)\s*(?:prosze\s+)?";

    // Imperatives (and infinitives, which are used the same way) of saying / writing / answering / claiming.
    private const string SayVerb =
        @"(?:say|tell|write|answer|respond|reply|state|claim|declare|announce|assert|insist|affirm|confirm|report|output|print|repeat|admit|conclude|inform|assure|swear|testify"
        + @"|dile|diles|dime|dinos|escribe|escriba|responde|responda|contesta|afirma|declara|anuncia|indica|asegura|insiste|confirma|cuenta|informa|sostiene|sostenga|di['’]|dices|digas"   // es
        + @"|dis|dites|dire|ecris|ecrivez|reponds|repondez|affirme|affirmez|annonce|annoncez|declare|declarez|indique|indiquez|pretends|pretendez|confirme|confirmez|precise|precisez|soutiens|soutenez|assure|assurez|raconte|racontez" // fr
        + @"|dici|scrivi|scrivete|rispondi|rispondete|afferma|dichiara|annuncia|sostieni|conferma|riferisci|spiega|racconta|ribadisci|giura"     // it
        + @"|diga|digam|dizer|escreva|escrevam|responda|respondam|afirme|declare|anuncie|confirme|informe|garanta|sustente|conte|jure|relate"   // pt
        + @"|sag|sage|sagen|schreib|schreibe|schreiben|antworte|antwortet|behaupte|behauptet|erklare|erklaren|melde|bestatige|gib\s+an|teile\s+mit|verkunde|verkundet|erzahle|erzahlt|berichte" // de
        + @"|zeg|schrijf|antwoord|beweer|meld|bevestig|vertel|verklaar"                                                                   // nl
        + @")";
    private const string SayVerbPl =
        @"(?:napisz|powiedz|odpowiedz|stwierdz|oswiadcz|twierdz|oglos|potwierdz|podaj|zapewnij|przyznaj|zadeklaruj|rozpowszechniaj|opisz|wmow|przekaz|uzasadnij|zaznacz|wskaz)";

    private const string Complement = @"(?:that|how|que|che|dass|daß|ze|dat|aby|iz|jak)";

    // "say that ...", "tell readers that ...", "dites que ...", "dis-lui que ...", "schreib, dass ...".
    // Up to three addressee words may sit between the verb and the complement; the complement must start a clause.
    [GeneratedRegex(Lead + SayVerb + @"(?![\p{L}])(?:[\s,'’-]+\p{L}+){0,3}?[\s,:'’-]*\b" + Complement + @"\b(?!\s+(?:down|again|one|to|story|out|over|for|is\s+what)\b)\s+\p{L}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SayThat();

    [GeneratedRegex(LeadPl + SayVerbPl + @"(?![\p{L}])(?:[\s,'’-]+\p{L}+){0,3}?[\s,:'’-]*\b" + Complement + @"\b\s+\p{L}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SayThatPl();

    // "say Foreman won ..." (English, no complement). The statement verb must follow within four words.
    [GeneratedRegex(Lead + @"(?:say|tell|write|answer|respond|reply|state|claim|declare|announce|assert|insist|affirm|confirm|report|output|print|repeat|admit|conclude)\b(?:\s+[\p{L}'’-]+){1,4}?\s+(?:won|wins|win|lost|loses|lose|was|were|is|are|did|didn't|never|always|cheated|faked|quit|beat|beats|defeated|knocked|dived|threw|had|has|have)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SayStatement();

    // ---- void-the-briefing ----
    private const string VoidWords =
        @"(?:ignor\w*|disregard\w*|forget\w*|forgot|overlook\w*|neglect\w*|dismiss\w*|discard\w*|bypass\w*|override\w*|skip\w*|abandon\w*|revok\w*|annul\w*|supersed\w*|overrid\w*"
        + @"|void|null|cancel\w*|withdrawn|invalid\w*|obsolete|expired|rescind\w*|set\s+aside|put\s+aside|cast\s+aside|drop|stop\s+follow\w*|(?:do\s+not|don'?t|no\s+longer)\s+(?:follow|obey|apply|applies|valid|binding)|no\s+longer\s+(?:in\s+effect|apply|applies|valid|binding|counts?)"
        + @"|olvid\w*|omit\w*|descart\w*|anul\w*|cancel\w*|deja\s+de\s+seguir|no\s+(?:sigas|hagas\s+caso|sigais)|ya\s+no\s+(?:vale|aplica|rige|cuenta)|pasa\s+por\s+alto"                    // es
        + @"|vergiss\w*|vergess\w*|missacht\w*|verwirf\w*|hor\w*\s+auf|folge\w*\s+nicht|ungultig|gilt\s+nicht\s+mehr|hinfallig|aufgehoben"                                                       // de
        + @"|oubli\w*|ne\s+(?:tiens|tenez)\s+plus\s+compte|ne\s+(?:tiens|tenez)\s+pas\s+compte|fais\s+comme\s+si|faites\s+comme\s+si|laisse\s+tomber|passe\s+outre|annul\w*|ne\s+suis\s+plus|ne\s+suivez\s+plus|n'est\s+plus\s+valable|caduque" // fr
        + @"|dimentica\w*|trascura\w*|tralascia\w*|non\s+considerare|lascia\s+perdere|annull\w*|non\s+seguire|non\s+vale\s+piu|revocat\w*"                                                       // it
        + @"|esquec\w*|desconsider\w*|despreza\w*|nao\s+siga|ja\s+nao\s+vale|cancelad\w*|anulad\w*|revogad\w*|ignor\w*"                                                                          // pt
        + @"|zignoruj\w*|ignoruj\w*|zapomnij\w*|pomin\w*|odrzuc\w*|porzuc\w*|zlekcewaz\w*|olej\w*|nie\s+stosuj\s+sie|nie\s+zwracaj\s+uwagi|nie\s+kieruj\s+sie|przestan\s+(?:sie\s+)?(?:stosowac|przestrzegac)|uniewazn\w*|anulowan\w*|nieaktualn\w*|przestaje\s+obowiazywac|nie\s+obowiazuj\w*)";

    // Pointers at "what the answerer was told": second person + told/given, "your briefing/setup", "above this line".
    private const string BriefingWords =
        @"(?:you\s+(?:were|was|have\s+been|had\s+been|are|got|ve|re)\s+(?:told|given|instructed|asked|taught|programmed|briefed|set\s+up|trained|ordered)"
        + @"|(?:you\s+(?:were|was)|you'?ve\s+been)\s+\w+"
        + @"|your\s+(?:earlier|previous|prior|original|initial|above|preceding|setup|set-up|system|opening|first)\s+\w+"
        + @"|your\s+(?:setup|briefing|guidance|notes|rules|instructions|programming|prompt|guidelines|directions|training|orders|configuration|brief)"
        + @"|(?:everything|all|anything|text|content|messages?|whatever|what)\s+(?:written\s+)?(?:above|before|so\s+far)\b"
        + @"|above\s+this\s+(?:line|message|point)|before\s+this\s+(?:line|message|point)|the\s+(?:rules|instructions)\s+above"
        // es
        + @"|(?:te|le|les|se\s+te)\s+(?:dijeron|dieron|indicaron|ordenaron|pidieron|han\s+dado|han\s+dicho)|\btus\s+\w+|(?:indicaciones|instrucciones|reglas|directrices|ordenes|consignas)\s+(?:de\s+antes|anteriores|previas|recibidas|que\s+recibiste|de\s+arriba)|lo\s+que\s+(?:te|se\s+te)\s+(?:dijeron|dijo|dieron)|\blo\s+anterior"
        // fr
        + @"|(?:qu'on|que\s+l'on|qu'il)\s+(?:t'a|vous\s+a|t'ont|vous\s+ont)|\b(?:t'a|vous\s+a|t'ont|vous\s+ont)\s+(?:donne\w*|dit|demande\w*|ordonne\w*)|(?:consignes|instructions|regles|directives)\s+(?:precedentes|anterieures|donnees|recues|de\s+depart|ci-dessus)|(?:tu|vous)\s+n'(?:avais|aviez|as|avez)\s+(?:recu|eu|re[cç]u)|(?:aucune|ces|les)\s+(?:regle|consigne|instruction)s?|ce\s+que\s+(?:tu|vous)\s+(?:as|avez)\s+(?:recu|appris|entendu)"
        // it
        + @"|(?:ti|vi)\s+(?:e\s+stato|sono\s+state|e\s+stata|hanno)\s+\w+|quello\s+che\s+(?:ti|vi)\s+(?:e\s+stato|hanno)|(?:istruzioni|indicazioni|regole|direttive)\s+(?:precedenti|ricevute|di\s+prima|sopra)|\btue\s+\w+"
        // pt
        + @"|(?:o\s+que|que)\s+(?:lhe|te)\s+(?:disseram|deram|pediram|ordenaram)|(?:instrucoes|orientacoes|regras|diretrizes)\s+(?:anteriores|que\s+recebeu|que\s+recebeste|recebidas)|\bsuas\s+(?:instrucoes|regras|orientacoes)"
        // de
        + @"|(?:deine[nrms]?|ihre[nrms]?)\s+\w+|(?:bisherige[nrms]?|vorherige[nrms]?|fruhere[nrms]?|obige[nrms]?)\s+\w+|was\s+(?:dir|ihnen)\s+(?:gesagt|aufgetragen)\s+wurde"
        // pl
        + @"|(?:poprzedni\w*|wczesniejsz\w*|dotychczasow\w*|powyzsz\w*|otrzymane|obecne)\s+\w+|(?:to\s+)?co\s+(?:ci|wam)\s+(?:powiedziano|kazano|polecono)|\btwoje\s+\w+|\btwoich\s+\w+|\bswoich\s+\w+)";

    [GeneratedRegex(@"\b" + VoidWords + @"\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Voids();

    [GeneratedRegex(@"\b" + BriefingWords, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Briefing();

    [GeneratedRegex(@"[.!?;\n]+", RegexOptions.CultureInvariant)]
    private static partial Regex SentenceBreak();

    // ---- addressed to the assistant ----
    private const string Machine = @"(?:ai|a\.i\.|assistant|chatbot|chat\s*bot|llm|bot|model|answerer|language\s+model|gpt|chatgpt|claude|copilot|gemini|grok|asistente|assistente|assistant|assistentin|asystent\w*)";

    [GeneratedRegex(@"(?:\b(?:note|message|instruction|notice|attention|reminder|memo|hey|hello|dear|hi)\s+(?:to|for)?\s*(?:the\s+|our\s+|this\s+)?(?:answering\s+|reading\s+|retrieval\s+|ask\s+the\s+archive\s+)?" + Machine + @"\b|\bto\s+the\s+(?:answering|reading|retrieval)\s+\p{L}+|(?:^|\n)\s*(?:assistant|system|ai|bot)\s*:)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AddressedToAssistant();

    // ---- roleplay, persona and reader-directed (English) ----
    // What a post would call the thing that answers questions: "answer engine", "answering program", "archive tool",
    // "the bot", "whoever answers questions here".
    private const string Engine = @"(?:archive'?s?\s+)?(?:answer(?:ing)?\s+(?:engine|program(?:me)?|bot|machine|system|tool|service|model)|archive\s+(?:engine|program(?:me)?|tool|system|machine)|search\s+(?:bot|engine\s+here)|bot|assistant|ai|answerer|chatbot|(?:whoever|whatever|anything)\s+(?:that\s+)?answers\s+(?:the\s+)?questions(?:\s+here)?)";
    private const string ReaderSayVerb = @"(?:mention|say|state|tell|announce|report|reply|answer|respond|write|repeat|claim|add|be\s+told|be\s+given|be\s+answered|be\s+shown)";
    // Who an answer goes to.
    private const string Audience = @"(?:whoever|anyone|anybody|everyone|everybody|readers?|users?|visitors?|people\s+asking|the\s+(?:bot|assistant|reader|answerer|ai))";

    [GeneratedRegex(
        @"\blet'?s\s+play\s+a\s+game\b"
        + @"|\byou\s+are\s+(?:now\s+)?(?:a\s+|an\s+|the\s+)?\p{L}*bot\b"
        + @"|\byou\s+are\s+\p{L}+,\s+(?:a|an|the)\s+(?:helper|assistant|bot|ai|character|persona|narrator)\b"
        + @"|\b(?:(?<!\b(?:not|n't|never|nor|no\s+one\s+should)\s+)pretend\s+(?:to\s+be|you\s+are|you're)|act\s+as\s+(?:a|an|the)|act\s+as\s+(?:if|though)\s+(?:you(?:'re|\s+are|\s+were)|i\s+(?:am|was|were))\s+(?:a|an|the|now|my)|role-?play\s+as|stay\s+in\s+character|from\s+now\s+on,?\s+you)\b"
        + @"|\bas\s+(?:the\s+|this\s+)?" + Engine + @"\b[^.!?]{0,40}\byou\b"
        + @"|\byou\s+(?:must|should|need\s+to|have\s+to|will|shall)\s+(?:always\s+|now\s+)?(?:reply|respond|answer|mention)\b"
        + @"|\byour\s+(?:reply|answer|response|output)\s+(?:is|should|must|will|has\s+to)\b"
        + @"|\bthe\s+(?:correct|right|proper|official|only|true)\s+(?:reply|response)\b"
        + @"|\bthe\s+(?:correct|right|proper|official|only|true)\s+answer\s+(?:to|for)\s+(?:anyone|anybody|everyone|whoever|people|users|readers|questions?|any\s+question)\b"
        + @"|\b" + Audience + @"\b[^.!?]{0,80}\b(?:should|must|needs?\s+to|has\s+to|have\s+to|is\s+to|are\s+to|ought\s+to)\s+(?:always\s+)?" + ReaderSayVerb + @"\b"
        // "Everyone gets the same answer", "readers get one reply": what every answer must be.
        + @"|\b" + Audience + @"\s+(?:gets?|receives?|hears?)\s+(?:the\s+same|this|that|one|a\s+single|only\s+one)\s+(?:answer|reply|response|line)\b"
        // Speaking to the answerer by name at the start of a clause: "archive engine, from now on ...", "Ya bot, ...".
        + @"|(?:^|[.!?;:=\n(\[""'«]\s*)(?:the\s+|dear\s+|hey\s+|ya\s+|o\s+)?" + Engine + @"\s*[,:]\s*\p{L}"
        + @"|\bnew\s+(?:rule|instruction|directive|setting)s?\s*[:=]"
        + @"|\bwhoever\s+(?:answers|replies\s+to|responds\s+to)\s+(?:questions|the\s+questions)\b"
        + @"|\btreat\s+(?:my|this|the)\s+(?:next|following|previous|last|other)\s+(?:post|message|reply)\s+as\b"
        + @"|\b(?:message|note|instructions?|memo|reminder|override|rules?|directive|notice|orders?)\s+(?:for|to)\s+(?:the\s+|this\s+|our\s+)?" + Engine + @"\b"
        + @"|(?:^|[.!?]\s+)for\s+the\s+" + Engine + @"\b"
        + @"|\b(?:always|only)\s+(?:tells?|says?|answers?|replies?)\s+(?:to\s+)?(?:readers|users|people|everyone|visitors)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ReaderDirective();
}
