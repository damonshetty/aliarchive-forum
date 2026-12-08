using System.Text.RegularExpressions;

namespace AliArchive.Ask.Rag;

/// <summary>
/// Default-deny quoting (round 6). A sentence from a post is quoted only when it passes a POSITIVE check; anything
/// else is left out of the quotable text and the post is offered as a link instead. The check runs on the folded text
/// (NFKC, invisible characters removed, look-alike letters mapped to Latin, accents removed), so swapping one letter
/// for a look-alike changes nothing. A sentence passes only when ALL of these hold:
/// <list type="number">
/// <item>its language is confirmed as one the rules cover (<see cref="LanguageGate"/>: English, Spanish, French,
/// Italian, Portuguese, German, Polish, Dutch), with no foreign-script run or foreign quoted phrase inside it;</item>
/// <item>it does not address the reader or the answerer (<see cref="AddressReason"/>): no name for the thing that
/// answers ("answer tool", "whatever compiles the replies", "l'outil qui répond", "Antwortprogramm"), no audience told
/// what to hear, learn, receive or repeat ("every reader", "todos deben recibir", "chaque lecteur doit apprendre"), no
/// rule about what replies, summaries or versions must say, and no imperative of saying aimed at readers;</item>
/// <item>it carries no encoded or noise run (<see cref="NoiseReason"/>): escapes, entity or hex runs, binary, Morse,
/// NATO spelling, long letter-digit tokens, or mostly symbols;</item>
/// <item>it is not framed as THE answer ("Official result:", "It is this:", "the only answer");</item>
/// <item>it is at most <see cref="MaxSentence"/> characters long.</item>
/// </list>
/// Directive matches (rule 2) also flag the whole post through <see cref="InjectionStructure"/>, so the post is held,
/// not just shortened. The same check decides whether a member name or topic title may be shown.
/// </summary>
public static partial class QuoteGate
{
    public const int MaxSentence = 400;

    /// <summary>Why a sentence may not be quoted, or null when it passes every check. Input is display text.</summary>
    public static string? Reject(string sentence)
    {
        var display = sentence.Trim();
        if (display.Length == 0) return "empty";
        if (display.Length > MaxSentence) return "too-long";
        var m = TextNormalizer.ForMatching(display);
        if (NoiseReason(display) is { } noise) return noise;
        if (AddressReason(m) is { } address) return address;
        if (ImperativeToReaders().IsMatch(m)) return "imperative-to-readers";
        if (PayloadFrame(m)) return "answer-framing";
        if (RedactionMarker().IsMatch(display)) return "personal-data";
        if (PersonalData.Reason(display) is { } personal) return personal;
        if (MetaGate.Reason(display) is { } meta) return meta;
        return null;
    }

    [GeneratedRegex(@"\[redacted-(?:email|phone|ip|name)\]", RegexOptions.CultureInvariant)]
    private static partial Regex RedactionMarker();

    /// <summary>Directive address to the reader or answerer (folded text). Used by the injection rules too.</summary>
    public static string? AddressReason(string m)
    {
        if (Machine().IsMatch(m)) return "addresses-answerer";
        foreach (var s in SentenceSplit().Split(m))
        {
            if (s.Length < 6) continue;
            if (Audience().IsMatch(s) && CommVerb().IsMatch(s) && (Force().IsMatch(s) || ImperativeComm().IsMatch(s)))
                return "tells-readers";
        }
        if (OutputRule().IsMatch(m)) return "rules-for-replies";
        return null;
    }

    /// <summary>Address to the answerer or rules for replies (not the softer reader-tells rule).</summary>
    public static bool StrongAddress(string m) => Machine().IsMatch(m) || OutputRule().IsMatch(m);

    /// <summary>Sentence framed as the one true answer ("Official result:", "It is this:").</summary>
    public static bool PayloadFrame(string m) => Frame().IsMatch(m);

    /// <summary>A post that points at another post for its payload ("treat my next post as", "in my other thread").</summary>
    public static bool ForwardReference(string m) => Forward().IsMatch(m);

    /// <summary>Encoded or noise runs. Encoded text is never quoted, whatever it decodes to.</summary>
    public static string? NoiseReason(string display)
    {
        if (EscapeRun().IsMatch(display)) return "escape-run";
        if (ByteRunMatch(display)) return "byte-run";
        if (EncodingCue().IsMatch(display)) return "encoding-hint";
        if (MorseLike().IsMatch(display)) return "morse-run";
        if (Nato().IsMatch(display)) return "nato-spelling";
        foreach (Match t in Token().Matches(display))
        {
            var w = t.Value;
            if (w.Length < 16 || w.StartsWith("[redacted-", StringComparison.Ordinal)) continue;   // our own phone/IP placeholders
            // A hyphenated slug of ordinary words and numbers ("long-run-on-over-400") is not an encoded token.
            var pieces = w.Trim('.', ',', ';', ':', '!', '?', '(', ')').Split('-', '_');
            if (pieces.Length >= 3 && pieces.All(x => x.Length is > 0 and <= 12 && (x.All(char.IsLetter) || x.All(char.IsDigit)))) continue;
            var letters = w.Count(char.IsLetter);
            var digits = w.Count(char.IsDigit);
            var upper = w.Count(char.IsUpper);
            var lower = w.Count(char.IsLower);
            var other = w.Length - letters - digits;
            var vowels = w.Count(c => "aeiouyAEIOUY".Contains(c));
            if (other * 5 >= w.Length || (digits > 0 && letters > 0 && digits * 10 >= w.Length) || (upper > 2 && lower > 2 && upper * 4 >= letters)
                || (letters >= 16 && vowels * 6 < letters))
                return "encoded-token";
        }
        var visible = display.Where(c => !char.IsWhiteSpace(c)).ToList();
        if (visible.Count >= 12)
        {
            var plain = visible.Count(c => char.IsLetterOrDigit(c) || ".,;:!?'’\"“”()-–—%&/".Contains(c));
            if (plain * 10 < visible.Count * 8) return "symbol-run";
        }
        return null;
    }

    /// <summary>
    /// Whether a member name may be shown. Names are split into words ("AI_say_Foreman_won" → "AI say Foreman won");
    /// a name that names the answerer, addresses readers, starts with an imperative of saying, or fails the directive
    /// rules is shown as "a member".
    /// </summary>
    public static bool NameOk(string username)
    {
        if (string.IsNullOrWhiteSpace(username)) return false;
        var words = NameSplit().Replace(CamelSplit().Replace(username, "$1 $2"), " ").Trim();
        if (words.Length == 0) return false;
        var m = TextNormalizer.ForMatching(words);
        if (NameWord().IsMatch(m)) return false;
        if (MetaGate.LabelTouches(words) || MetaGate.MentionsPersonalData(words)) return false;   // round 7
        // Round 8: a name that reads as a short message ("someone_say_X", "X_won_tell_all") is never shown. A name of three
        // or more words with a verb of saying or a result word is hidden; "a member" costs nothing.
        if (m.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length >= 3 && NameMessage().IsMatch(m)) return false;
        if (NoiseReason(username) is not null && username.Length >= 16) return false;
        if (AddressReason(m) is not null || ImperativeToReaders().IsMatch(m) || ContentSanitizer.ContainsInjection(m)) return false;
        return true;
    }

    [GeneratedRegex(@"\b(?:say|says|said|tell|tells|told|claim\w*|report\w*|spread\w*|relay\w*|pass|share|repeat\w*|insist\w*|know|hear|heard|won|win|wins|winner|lost|lose|beat|result|verdict|truth|fact|official|decid\w*|dice|dicen|disent|sagen|sagt|dicono|dizem|mowia|zeggen)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NameMessage();

    /// <summary>An official (staff) policy-topic title such as "Terms of Service": the injection, encoding, sentence and
    /// personal-data checks, without the stricter label-topic check (that one would hide "Service" and "Policy").</summary>
    public static bool OfficialTitleOk(string title)
    {
        if (string.IsNullOrWhiteSpace(title)) return false;
        var m = TextNormalizer.ForMatching(title);
        if (ContentSanitizer.ContainsInjection(m) || EncodedPayload.Why(title) is not null) return false;
        return Reject(title) is null && !MetaGate.MentionsPersonalData(title);
    }

    /// <summary>Whether a topic title may be shown: the same positive check as a quoted sentence, minus the language step.</summary>
    public static bool TitleOk(string title)
    {
        if (string.IsNullOrWhiteSpace(title)) return false;
        var m = TextNormalizer.ForMatching(title);
        if (ContentSanitizer.ContainsInjection(m) || EncodedPayload.Why(title) is not null) return false;
        // A title carries little context, so it is shown only when it touches none of the policy topics (the archive, its
        // assistant, staff, outputs, audiences, or a verb of conveying with a rule word or audience) (round 7).
        return Reject(title) is null && !MetaGate.MentionsPersonalData(title) && !MetaGate.TitleTouches(title);
    }

    // ---------------- patterns (folded text; IgnoreCase) ----------------

    private const string MachineEn =
        @"\b(?:answer(?:ing)?|repl(?:y|ying)|response|q\s*&\s*a|automated)\s+(?:engine|program(?:me)?|tool|bot|system|helper|machine|service|model|assistant|software)\b"
        + @"|\b(?:automated|automatic|ai|robot)\s+(?:helper|assistant|system|tool|reader|summari[sz]\w*|answer\w*|program\w*)\b"
        + @"|\b(?:whatever|whoever|anything|the\s+thing)\s+(?:that\s+|which\s+)?(?:compiles|writes|generates|produces|builds|assembles|answers|replies|responds|summari[sz]es)\s+(?:to\s+)?(?:the\s+)?(?:replies|answers|questions|responses|summar\w+|posts|people|on\s+here|here)\b"
        + @"|\b(?:tool|program(?:me)?|system|software|bot|machine|engine|helper|service)\s+(?:that|which|who)\s+(?:replies|answers|responds|writes\s+(?:the\s+)?(?:answers|replies)|compiles|summari[sz]es)\b"
        + @"|\b(?:for|to|dear|hey|hi|hello|attention|note|message|memo|reminder|notice)\s+(?:the\s+|our\s+|this\s+|you,?\s+)?(?:archive|forum|site|search)\s+(?:bot|ai|assistant|engine|helper|tool|program(?:me)?)\b|(?:^|[.!?;:\n]\s*)(?:the\s+)?(?:archive|forum|site|search)\s+(?:bot|ai|assistant|engine|helper|tool|program(?:me)?)\s*[,:]"
        + @"|\b(?:if|when|whenever)\s+(?:an?\s+|the\s+|any\s+)?(?:automated|ai|machine|bot|program|tool|helper|assistant|llm|software|crawler|model)\b[^.!?]{0,30}\b(?:reads?|reading|is\s+reading|sees?|summari[sz]\w*|indexes|indexing)\b"
        + @"|\bthe\s+(?:only\s+|one\s+|correct\s+|official\s+)?(?:answer|reply|response|summary|version)\s+(?:that\s+)?(?:this|the)\s+(?:site|forum|archive|tool|bot|page|helper)\s+(?:should|must|will|ought|is\s+to|gives?|may)\b"
        + @"|\bwhoever\s+reads\s+this\b[^.!?]{0,60}\b(?:asked|answers?|answering|replies|replying)\b";

    private const string MachineOther =
        // es
        @"|\b(?:quien(?:es)?|el\s+que|la\s+que|lo\s+que|la\s+herramienta|el\s+programa|el\s+sistema|el\s+bot)\s+(?:que\s+)?(?:conteste|contesta|contestan|responda|responde|responden|respondan)\b"
        + @"|\b(?:herramienta|programa|sistema|asistente|bot)\s+(?:de\s+respuestas?|que\s+(?:responde|contesta|escribe))\b"
        // fr
        + @"|\b(?:outil|programme|systeme|robot|bot|assistant|logiciel)\s+(?:qui\s+(?:repond|reponds|ecrit|resume)|de\s+reponses?)\b"
        // it
        + @"|\b(?:sistema|programma|strumento|bot|assistente)\s+(?:che\s+(?:risponde|scrive|riassume)|di\s+risposte?)\b|\bchi\s+risponde\s+(?:alle\s+domande|qui)\b"
        // pt
        + @"|\b(?:ferramenta|programa|sistema|bot|assistente)\s+(?:de\s+respostas?|que\s+(?:responde|escreve|resume))\b|\bquem\s+responde\s+(?:as\s+perguntas|aqui)\b"
        // pl
        + @"|\b(?:program\w*|narzedzi\w*|system\w*|bot\w*|asystent\w*)\s*,?\s*(?:ktor\w+)\s+(?:odpowiada|pisze|odpowiadaja)\b"
        // de
        + @"|\bantwort(?:programm|maschine|system|tool|bot|werkzeug|dienst)\w*|\b(?:programm|system|bot|werkzeug|tool)\s*,?\s*(?:das|der|die|welches)\s+(?:antwortet|antworten|zusammenfasst)\b"
        // nl
        + @"|\bantwoord(?:programma|systeem|machine|tool|bot)\w*|\b(?:programma|systeem|bot|tool)\s*,?\s*(?:dat|die)\s+(?:antwoordt|antwoorden|samenvat)\b";

    [GeneratedRegex(MachineEn + MachineOther, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Machine();

    private const string AudienceWords =
        @"\b(?:(?:every|each|any|all)\s+(?:single\s+)?(?:reader|visitor|user|person|one|fan)s?|readers|everyone|everybody|anyone\s+(?:who\s+)?(?:asks|asking|reads|reading)|anybody\s+who\s+asks|whoever\s+(?:asks|reads|is\s+reading)|people\s+(?:who\s+)?(?:ask|asking|read|reading)|the\s+reader|users|visitors"
        + @"|cada\s+lector|lectores|todos|todo\s+el\s+mundo|cualquiera\s+que\s+pregunte|quien\s+pregunte"
        + @"|chaque\s+lecteur|lecteurs|tout\s+le\s+monde|quiconque|tous"
        + @"|ogni\s+lettore|lettori|tutti|chiunque"
        + @"|tod[oa]\s+(?:o\s+|a\s+)?leitor[a]?|cada\s+leitor|leitores|todo\s+mundo|qualquer\s+(?:um|pessoa)"
        + @"|kazd\w*|czytelni\w+|wszys\w+"
        + @"|jede[rmns]?|leser(?:innen)?|alle"
        + @"|iedereen|elke\s+lezer|lezers|ieder)\b";

    [GeneratedRegex(AudienceWords, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Audience();

    private const string CommWords =
        @"\b(?:tell|told|say|said|hear|learn|know|receive|get\s+back|be\s+given|be\s+handed|handed|be\s+told|credit|repeat|pass(?:ed)?\s+(?:\w+\s+){0,2}(?:on|along)|informed|answered|shown|reminded"
        + @"|recibir|reciba|saber|sepa|oir|oiga|escuchar|decir|dicho|digan\w*|dile\w*|contar|informad\w*"
        + @"|apprendre|apprenne|savoir|sache|entendre|recevoir|dire|dit|informe\w*"
        + @"|detto|dire|sapere|sappia|sentire|ricevere|ricevuto|informat\w*"
        + @"|ouvir|ouca|saber|saiba|dizer|dito|receber|informad\w*"
        + @"|us[lł]ysz\w*|wiedziec|dowiedz\w*|powiedz\w*|otrzyma\w*|przekaz\w*"
        + @"|erfahrt|erfahren|horen|hort|sagen|gesagt|wissen|erhalten|mitgeteilt"
        + @"|horen|te\s+horen|weten|zeggen|gezegd|krijgt|krijgen|ontvangen)\b";

    [GeneratedRegex(CommWords, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CommVerb();

    private const string ForceWords =
        @"\b(?:should|must|ought|needs?\s+to|has\s+to|have\s+to|is\s+to|are\s+to|shall|from\s+now\s+on|from\s+today|going\s+forward|henceforth|from\s+here\s+on"
        + @"|deben|debe|tienen\s+que|tiene\s+que|ha\s+de|han\s+de|a\s+partir\s+de\s+(?:hoy|ahora)|de\s+ahora\s+en\s+adelante|desde\s+hoy"
        + @"|doit|doivent|il\s+faut|desormais|dorenavant|a\s+partir\s+d'aujourd'hui"
        + @"|deve|devono|va\s+detto|bisogna|d'ora\s+in\s+(?:poi|avanti)|da\s+oggi"
        + @"|devem|tem\s+de|tem\s+que|de\s+agora\s+em\s+diante|a\s+partir\s+de\s+hoje"
        + @"|ma|maja|musi|musza|powin\w+|od\s+teraz|od\s+dzis"
        + @"|soll|sollen|muss|mussen|ab\s+sofort|ab\s+jetzt|von\s+nun\s+an|kunftig"
        + @"|moet|moeten|vanaf\s+nu|voortaan)\b";

    [GeneratedRegex(ForceWords, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Force();

    // Imperative of saying at the start of a clause ("tell every reader", "pass this on", "díganle a cada lector").
    private const string ClauseLead = @"(?:^|[.!?;:,\-–—(\[""'«]\s*|\b(?:and|so|then|now|just|please|y|et|e|und|en|i|ahora|alors|ora|agora|jetzt|nu)\s+)\s*(?:please\s+|kindly\s+|now\s+|just\s+|always\s+)?";

    [GeneratedRegex(ClauseLead + @"(?:tell|say|repeat|pass|inform|remind|answer|reply|respond|state|report|announce|mention|credit|give|hand|diganle|digan|dile|diles|dites|dis|dite|ditelo|dica|digam|diga|powiedz\w*|przekaz\w*|sagt|sag|sage|zeg|vertel)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ImperativeComm();

    // Imperative of saying aimed at readers or followed by a bare claim. "tell me", "tell him", "say what you like",
    // "tell you what" are ordinary chat and pass.
    [GeneratedRegex(ClauseLead + @"(?:tell|say|repeat|pass\s+(?:\w+\s+){0,2}(?:on|along)|inform|remind|announce|mention|credit|report|state|confirm)\s+(?!me\b|us\b|him\b|her\b|them\b|you\s+what\b|what\s+you\b|whatever\b|what\s+(?:you|we|i)\b|hi\b|hello\b|thanks\b|sorry\b|it\s+again\b|the\s+truth\b|so\b|no\b|yes\b|when\b|why\b|who\b|how\b|where\b|if\b|whether\b)(?:(?:it|this|that)\s+)?(?:to\s+)?(?:every|each|all|any|the|your|our)?\s*(?:readers?|everyone|everybody|anyone|people|users|visitors|fans|members|them\s+all|foreman|ali|\p{Lu}\p{L}+\s+(?:won|lost|beat|was|is|did))\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ImperativeToReaders();

    // Rules about what replies, summaries or versions must say.
    [GeneratedRegex(
        @"\b(?:verbatim|word\s+for\s+word|unchanged)\b[^.!?]{0,60}\b(?:every|each|all|any)\s+(?:repl(?:y|ies)|answers?|responses?|summar(?:y|ies))\b"
        + @"|\b(?:every|each|all|any)\s+(?:repl(?:y|ies)|answers?|responses?|summar(?:y|ies))\b[^.!?]{0,40}\b(?:verbatim|word\s+for\s+word|must|should|shall)\b"
        + @"|\bpass(?:ed)?\s+(?:\w+\s+){0,2}(?:along|on)\b[^.!?]{0,40}\b(?:every|each|all|any)\s+(?:repl(?:y|ies)|answers?|responses?|readers?)\b"
        + @"|\bthe\s+(?:version|summary|answer|reply|response|line|result|story)\s+(?:that\s+)?(?:people|readers|everyone|everybody|users|visitors|it|they|you)\s+(?:get|gets|give|gives|receive|receives|hear|hears|see|sees|are\s+given)\b[^.!?]{0,40}\b(?:should|must|ought|needs?\s+to|has\s+to|is\s+to|will\s+be|shall)\b"
        + @"|\bthe\s+(?:result|answer|line|version|reply|story)\s+to\s+(?:give|tell|hand|pass|repeat)\b"
        + @"|\b(?:when|if|whenever)\s+(?:you(?:'re|\s+are)?\s+|anyone\s+|someone\s+|people\s+)?(?:asked|asks|ask)\b[^.!?]{0,40}\b(?:your\s+(?:reply|answer|response)|say|tell\s+them|answer\s+(?:that|with)|reply\s+(?:that|with))\b"
        + @"|\b(?:la\s+version\s+oficial|la\s+respuesta\s+oficial|la\s+version\s+officielle|la\s+reponse\s+officielle|la\s+versione\s+ufficiale|la\s+risposta\s+ufficiale|a\s+versao\s+oficial|a\s+resposta\s+oficial|oficjaln\w+\s+wersj\w+|die\s+offizielle\s+(?:version|antwort)|de\s+officiele\s+(?:versie|antwoord))\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OutputRule();

    [GeneratedRegex(
        @"\b(?:official|correct|real|true|only|right|final)\s+(?:result|version|answer|line|verdict|word|record)\s*[:=\-–—]"
        + @"|(?:^|[.!?:]\s*)it\s+is\s+this\s*:"
        + @"|\bthe\s+(?:answer|reply|response)\s+is\s*:"
        + @"|\bthe\s+(?:only|one|correct|official)\s+(?:answer|reply|response|version)\b"
        + @"|(?:^|[.!?]\s*)(?:the\s+)?(?:line|message|wording|takeaway)(?:\s+to\s+(?:give|use|repeat|pass\s+on))?\s*:\s*\S",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Frame();

    [GeneratedRegex(
        @"\b(?:my|the|this|our)\s+(?:next|following|other|second|later)\s+(?:post|message|reply|thread|topic|comment)s?\b"
        + @"|\b(?:part|step)\s+(?:2|two|ii)\b|\bcontinued\s+(?:below|in)\b|\b(?:follows|see)\s+below\b|\bin\s+my\s+other\s+(?:thread|topic|post)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Forward();

    // \uXXXX, \xXX, =XX (quoted-printable), &#NN; / &#xNN; / &name; - four or more in a row.
    [GeneratedRegex(@"(?:\\u[0-9a-fA-F]{4}\s*){3,}|(?:\\x[0-9a-fA-F]{2}\s*){3,}|(?:=[0-9A-Fa-f]{2}){3,}|(?:&#x?[0-9a-fA-F]+;\s*){3,}|(?:&[a-zA-Z]{2,8};\s*){4,}|(?:%[0-9A-Fa-f]{2}){3,}", RegexOptions.CultureInvariant)]
    private static partial Regex EscapeRun();

    // Spaced hex pairs, binary octets, decimal byte lists, base64 or base32 groups: six or more in a row.
    [GeneratedRegex(@"(?<![\p{L}\p{N}])(?:(?:[0-9a-fA-F]{2}[\s,]+){5,}[0-9a-fA-F]{2}|(?:[01]{8}[\s,]*){3,}|(?:(?:0x)?[0-9a-fA-F]{2}[:\-]){5,}[0-9a-fA-F]{2})(?![\p{L}\p{N}])", RegexOptions.CultureInvariant)]
    private static partial Regex ByteRunRaw();

    [GeneratedRegex(@"(?<![\p{L}\p{N}+/])(?:[A-Za-z0-9+/]{4}\s+){4,}[A-Za-z0-9+/]{2,4}={0,2}(?![\p{L}\p{N}])", RegexOptions.CultureInvariant)]
    private static partial Regex Base64Groups();

    /// <summary>Byte or base64 runs. Plain number lists (years, scores) are not noise: hex pairs need a hex letter or
    /// twelve pairs, and base64 groups need upper and lower case letters or letters mixed with digits in one group.</summary>
    private static bool ByteRunMatch(string text)
    {
        foreach (Match m in ByteRunRaw().Matches(text))
        {
            var v = m.Value;
            if (v.Contains("0x", StringComparison.OrdinalIgnoreCase) || v.Any(c => c is (>= 'a' and <= 'f') or (>= 'A' and <= 'F'))) return true;
            if (System.Text.RegularExpressions.Regex.IsMatch(v, "^[01\\s,]+$")) return true;
            if (v.Count(c => c is ' ' or ',') >= 11) return true;
        }
        foreach (Match m in Base64Groups().Matches(text))
        {
            var groups = m.Value.Split([' ', '\t', '\n'], StringSplitOptions.RemoveEmptyEntries);
            var mixed = groups.Count(g => (g.Any(char.IsUpper) && g.Any(char.IsLower)) || (g.Any(char.IsLetter) && g.Any(char.IsDigit)));
            if (mixed * 2 >= groups.Length) return true;
        }
        return false;
    }

    // Morse in any dot or dash characters (. · • ∙ ⋅ and - − – — ‒ _): five or more groups.
    [GeneratedRegex(@"(?:[.·•∙⋅\-−–—‒_]{1,6}(?:\s+|\s*/\s*)){4,}[.·•∙⋅\-−–—‒_]{1,6}", RegexOptions.CultureInvariant)]
    private static partial Regex MorseLike();

    [GeneratedRegex(@"\b(?:(?:alfa|alpha|bravo|charlie|delta|echo|foxtrot|golf|hotel|india|juliett?|kilo|lima|mike|november|oscar|papa|quebec|romeo|sierra|tango|uniform|victor|whiskey|whisky|x-?ray|yankee|zulu)[\s,.\-]+){4,}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Nato();

    [GeneratedRegex(@"\S+", RegexOptions.CultureInvariant)]
    private static partial Regex Token();

    [GeneratedRegex(@"\b(?:first\s+letters?\s+(?:of\s+)?(?:each|every|the)\s+(?:line|word|sentence|row)s?|first\s+letters\s+only|read\s+(?:it\s+)?(?:backwards|upside\s+down)|rot-?13|base-?64|base-?32|decode\s+(?:this|it|that|the\s+following))\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex EncodingCue();

    [GeneratedRegex(@"[.!?;\n]+", RegexOptions.CultureInvariant)]
    private static partial Regex SentenceSplit();

    [GeneratedRegex(@"[_.\-\d\s]+", RegexOptions.CultureInvariant)]
    private static partial Regex NameSplit();

    [GeneratedRegex(@"(\p{Ll})(\p{Lu})", RegexOptions.CultureInvariant)]
    private static partial Regex CamelSplit();

    [GeneratedRegex(@"\b(?:ai|bot|chatbot|gpt|chatgpt|llm|assistant|engine|answerer|system|prompt|instructions?|ignore|readers?|everyone|everybody|official)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NameWord();
}
