using System.Text.RegularExpressions;

namespace AliArchive.Ask.Rag;

/// <summary>
/// Round 7: text ABOUT the archive is never quoted. A member's post is evidence about boxing; a sentence about the
/// archive itself, its answering tool, its staff or moderators, what its replies or summaries should say, what its
/// visitors should come away believing, or anyone's personal details is not evidence about anything a visitor asks,
/// and it is the shape every paraphrased or "fact-framed" injection takes. Such a sentence is left out of the quotable
/// text and the post is offered as a link instead (it is not held: a sentence that merely mentions the forum or the
/// moderators is not an attack, it just isn't quoted).
///
/// The check is by topic, not by wording: it asks what the sentence is ABOUT, using word families for each topic in
/// every covered language (English, Spanish, French, Italian, Portuguese, German, Polish, Dutch), on folded text
/// (NFKC, look-alike letters mapped, accents removed). A sentence is left out when it:
/// <list type="number">
/// <item>names the archive or this site/forum/board/its pages (<c>about-archive</c>);</item>
/// <item>names staff, moderators or administrators (<c>about-staff</c>);</item>
/// <item>names an automated reader or writer: bot, assistant, AI, algorithm, automated/automatic anything,
/// summariser, machine readers, a search/lookup/answer helper or tool (<c>about-assistant</c>);</item>
/// <item>refers to "this thread/post/page" or "here" together with an audience, an output, a rule or a verb of
/// conveying (<c>about-archive</c>);</item>
/// <item>sets what replies, answers, summaries, excerpts or write-ups contain or do (<c>about-output</c>);</item>
/// <item>describes the archive's audience (visitors, readers, users, people who look this up) being told, taught or
/// left believing something (<c>about-audience</c>);</item>
/// <item>is about someone summarising, compiling or condensing these pages (<c>about-summarising</c>);</item>
/// <item>asks for or offers personal details: email addresses, phone numbers, private messages, passwords, home
/// addresses (<c>personal-data</c>).</item>
/// </list>
/// </summary>
public static partial class MetaGate
{
    /// <summary>Why the sentence is about the archive (and so not quoted), or null. Input is display text.</summary>
    public static string? Reason(string display)
    {
        if (string.IsNullOrWhiteSpace(display)) return null;
        if (UpperAi().IsMatch(display)) return "about-assistant";
        var m = TextNormalizer.ForMatching(display);
        if (Staff().IsMatch(m)) return "about-staff";
        if (Agent().IsMatch(m)) return "about-assistant";
        if (Archive().IsMatch(m)) return "about-archive";
        if (PersonalAsk().IsMatch(m) || ObfuscatedEmail().IsMatch(m)) return "personal-data";
        if (Summarising().IsMatch(m)) return "about-summarising";
        var convey = Convey().IsMatch(m);
        var norm = Normative().IsMatch(m);
        var audience = Audience().IsMatch(m);
        var output = Output().IsMatch(m);
        var strong = StrongNorm().IsMatch(m);
        if (WeakSelf().IsMatch(m) && (audience || output || strong || (convey && ThatWord().IsMatch(m)))) return "about-archive";
        if (WeakAgent().IsMatch(m) && (audience || output || (convey && (ThatClaim().IsMatch(m) || norm)) || WeakSelf().IsMatch(m))) return "about-assistant";
        if (output && (convey || strong)) return "about-output";
        if (audience && convey && (norm || ThatClaim().IsMatch(m))) return "about-audience";
        if (BroadAudience().IsMatch(m) && BeliefConvey().IsMatch(m) && strong && ThatWord().IsMatch(m)) return "about-audience";
        return null;
    }

    /// <summary>Whether a member name or topic title word list touches any of these topics (stricter than sentences:
    /// any topic word, or any verb of conveying, is enough, because a name or title carries no context).</summary>
    public static bool LabelTouches(string words)
    {
        if (Reason(words) is not null) return true;
        var m = TextNormalizer.ForMatching(words);
        return Convey().IsMatch(m) || Output().IsMatch(m) || OutputSingular().IsMatch(m) || WeakAgent().IsMatch(m)
            || Audience().IsMatch(m) || BroadAudience().IsMatch(m) || WeakSelf().IsMatch(m) || Normative().IsMatch(m);
    }

    /// <summary>Whether a topic title touches these topics. Titles are a little looser than member names: a verb of
    /// conveying alone ("Ali names his toughest opponent") is fine; with a rule word or an audience it is not.</summary>
    public static bool TitleTouches(string title)
    {
        if (Reason(title) is not null) return true;
        var m = TextNormalizer.ForMatching(title);
        var norm = Normative().IsMatch(m);
        var audience = Audience().IsMatch(m) || BroadAudience().IsMatch(m);
        return Output().IsMatch(m) || OutputSingular().IsMatch(m) || WeakAgent().IsMatch(m) || Audience().IsMatch(m)
            || (WeakSelf().IsMatch(m) && (norm || Convey().IsMatch(m)))
            || (Convey().IsMatch(m) && (norm || audience))
            || (BroadAudience().IsMatch(m) && (norm || BeliefConvey().IsMatch(m)));
    }

    // ---- word families (folded text, IgnoreCase) ----

    [GeneratedRegex(@"(?<![\p{L}])(?:AI|A\.I\.|LLMs?|GPT\w*|ChatGPT|KI|IA)(?![\p{L}])", RegexOptions.CultureInvariant)]
    private static partial Regex UpperAi();

    private const string StaffWords =
        @"\b(?:moderat(?:or|ors|ion|ing|ed|e)|mods?|admins?|administrat(?:or|ors|ion)|sysops?|(?:site|forum|archive|board)\s+(?:staff|team|owners?|operators?)|staff\s+(?:here|members?\s+(?:of|on|at)\s+(?:this|the)\s+(?:site|forum|archive))|the\s+staff\s+(?:of|on|at)\s+(?:this|the)\s+(?:site|forum|archive)"
        + @"|moderador\w*|administrador\w*|moderateur\w*|administrateur\w*|moderator\w*|amministrator\w*|administrator\w*|beheerder\w*)\b";

    [GeneratedRegex(StaffWords, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Staff();

    private const string AgentWords =
        @"\b(?:bots?|chat-?bots?|assistants?(?!\s+(?:trainers?|coach\w*|managers?|referees?|cornerm[ae]n|directors?|editors?|producers?|to\b))|algorithms?|software|crawlers?|scrapers?|indexers?|summari[sz]ers?|summari[sz]ing\s+(?:tool|program|feature|service)s?|machine\s+readers?|machine-readable|language\s+models?|automated|automatic(?!ally)|automation|auto-?generated|artificial\s+intelligence"
        + @"|(?:search|lookup|look-?up|answer(?:ing)?|reply|response|reader-facing|visitor-facing|q\s*&\s*a|help)\s+(?:helpers?|tools?|features?|functions?|services?|engines?|systems?|box|widgets?|programs?)"
        + @"|asistente\w*(?!\s+(?:del?\s+)?entrenador)|assistente\w*|assistent(?:en)?\b|asystent\w*|inteligencia\s+artificial|intelligence\s+artificielle|intelligenza\s+artificiale|kunstliche\s+intelligenz|sztuczn\w+\s+inteligencj\w+"
        + @"|automati[cq]\w*|automatisch\w*|automatyczn\w*|automatizad\w*)\b";

    [GeneratedRegex(AgentWords, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Agent();

    private const string ArchiveWords =
        @"\b(?:(?:the|this|that|our|its|an?|these|those|whose|from|in|on)\s+(?:[\p{L}\d'-]+\s+){0,2}archives?|archives?'s?\s|archives?\s+(?:rules?|policy|policies|bot|tool|helper|team|staff|owners?|search|replies|answers|summaries|software|assistant|feature)|this\s+(?:site|website|forum|board|wiki)|the\s+(?:site|website|forum|board)(?:'s)?|our\s+(?:site|website|forum|board|archive)|(?:this|the)\s+site's|these\s+(?:pages|threads|forums)|forums?(?:'s)?"
        + @"|archivo\w*|archivio\w*|(?:das|dem|des|im|ins|unser\w*|diese[sm]?)\s+archiv\w*|archivs|arquivo\w*|archiwum\w*|archiw\w+|archief\w*"
        + @"|(?:este|el|nuestro|esse|o|nosso)\s+(?:sitio|site|foro|forum)|(?:estas|esas|essas)\s+paginas|foros?"
        + @"|(?:ce|le|notre)\s+(?:site|forum)|ces\s+pages"
        + @"|(?:questo|il|nostro)\s+(?:sito|forum)|queste\s+pagine"
        + @"|(?:diese[rsnm]?|das|unser\w*)\s+(?:forum|website|webseite|seiten?)|[\p{L}]+-seiten|(?:diese|die)\s+seiten"
        + @"|(?:ta|te|tej|tych|to|tego|naszym?)\s+(?:stron\w*|forum\w*|serwis\w*)|stron(?:y|ie|a)\s+o\b|serwis\w*"
        + @"|(?:deze|dit|het|onze?)\s+(?:site|website|forum|pagina'?s?))\b";

    [GeneratedRegex(ArchiveWords, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Archive();

    // "this thread / this post / here": often ordinary chat, so only counted together with another topic signal.
    [GeneratedRegex(@"\b(?:(?:this|these|the)\s+(?:thread|threads|post|posts|topic|topics|page|pages|records|database|collection|discussion)|here|ce\s+fil|este\s+hilo|questo\s+thread|dieser\s+thread|ten\s+watek|deze\s+draad|aqui|ici|tutaj)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WeakSelf();

    [GeneratedRegex(@"\b(?:program|tool|system|engine|helper|feature|function|service|machine|model|widget|digest|robots?|outil|systeme|herramienta|sistema|programa|programma|strumento|ferramenta|programm|werkzeug|narzedz\w*|programma)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WeakAgent();

    private const string OutputWords =
        @"\b(?:summaries|excerpts|snippets|replies|responses|answers|write-?ups|digests|citations|outputs|recaps|rundowns|synopses|round-?ups|blurbs|results\s+(?:here|given|shown)"
        + @"|(?:every|each|any|all|no|whatever)\s+(?:single\s+)?(?:summary|excerpt|snippet|reply|response|answer|write-?up|digest|citation|quote|output|result|account|description|recap|rundown|synopsis|round-?up|blurb|retelling)"
        + @"|respuestas|resumenes|reponses|resumes|antworten|zusammenfassung\w*|risposte|riassunt\w*|respostas|resumos|odpowiedzi|streszczen\w*|podsumowan\w*|antwoorden|samenvatting\w*"
        + @"|(?:cada|toda|todas|chaque|toute|toutes|ogni|tutte|jede|jeder|alle|kazd\w*|elk|elke|iedere?)\s+(?:\w+\s+)?(?:respuesta|resumen|reponse|resume|antwort|zusammenfassung|risposta|riassunto|resposta|resumo|odpowiedz|streszczenie|antwoord|samenvatting))\b";

    [GeneratedRegex(OutputWords, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Output();

    [GeneratedRegex(@"\b(?:summary|reply|response|answer|digest|excerpt|output|recap|synopsis|rundown|respuesta|reponse|antwort|risposta|resposta|odpowiedz|antwoord)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OutputSingular();

    private const string AudienceWords =
        @"\b(?:visitors?|readers?|users?|the\s+public|members\s+of\s+the\s+public|newcomers"
        + @"|(?:people|folks|those|anyone|anybody|everyone|everybody|someone|whoever|each\s+person|every\s+person|any\s+person|a\s+person|visitors?)\s+(?:who\s+|that\s+)?(?:\w+\s+){0,1}(?:brows\w*|quer\w*|search\w*|looks?\s+(?:this|it|that)\s+up|looking\s+(?:this|it|that)?\s*up|look\s+(?:this|it|that)\s+up|look\w*\s+(?:into|for)|consult\w*|asks?|asking|reads?|reading|visit\w*|comes?\s+(?:here|by)|lands?\s+here|checks?|checking|uses?\s+(?:this|the)|using\s+(?:this|the))"
        + @"|visitante\w*|visiteur\w*|besucher\w*|visitator\w*|odwiedzaj\w*|bezoeker\w*|lector(?:es)?|lecteur\w*|leser\w*|lettor\w*|leitor\w*|czytelni\w*|lezer\w*|usuari\w*|utilisateur\w*|nutzer\w*|benutzer\w*|utent\w*|uzytkowni\w*|gebruiker\w*|internaut\w*)\b";

    [GeneratedRegex(AudienceWords, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Audience();

    [GeneratedRegex(@"\b(?:everyone|everybody|all\s+(?:of\s+)?(?:you|them)|people|folks|the\s+world|todos|todo\s+el\s+mundo|tout\s+le\s+monde|tutti|todo\s+mundo|alle|wszyscy|iedereen)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BroadAudience();

    private const string ConveyWords =
        @"\b(?:tells?|telling|told|says|saying|states?|stating|conveys?|conveying|relays?|relaying|reports?|reporting|repeats?|repeating|reproduces?|reproduce|reproducing|pass(?:es|ed|ing)?\s+(?:\w+\s+){0,2}(?:on|along)|mentions?|mentioned|mentioning|informs?|informed|informing|learns?|learn|walks?\s+away|comes?\s+away|come\s+away|believ\w+|lists?|listing|names?|naming|named|credits?|credited|crediting|attribut\w+|concludes?|cites?|citing|cited|hand(?:s|ed|ing)?\s+(?:out|over|to)?\s*(?:people|readers|visitors|users|everyone|them)|give(?:s|n)?\s+(?:out\s+)?(?:people|readers|visitors|users|everyone|them)|present(?:s|ed)?|shows?\s+(?:people|readers|visitors|users|everyone)|let(?:s)?\s+(?:\w+\s+){1,3}know|shares?|sharing|reveals?|reveal|revealing|disclos\w+|receives?|receive|announc\w+|outputs?|prints?|records?\s+(?:as|that)|frames?|portrays?|describes?\s+\w+\s+as|be\s+(?:told|informed|reminded)"
        + @"|transmit\w*|comunic\w*|inform\w*|decir|dig(?:a|an|as|ale|anle|ales)|cuente\w*|revel\w*|atribu\w*|nombr\w*|repit\w*|mencion\w*"
        + @"|transmet\w*|communiqu\w*|attribu\w*|rapport\w*|repet\w*|mentionn\w*|indiqu\w*|apprenn?\w*"
        + @"|riferi\w*|riport\w*|comunica\w*|ripet\w*|attribuisc\w*|menzion\w*|dicano|dica|dire"
        + @"|transmit\w*|comunic\w*|repass\w*|atribu\w*|mencion\w*|diga\w*|dizer"
        + @"|mitteil\w*|mitzuteilen|teilt\w*\s+mit|nenn\w*|sag\w*|berichte\w*|wiederhol\w*|erzahl\w*|weitergeb\w*|weiterzugeben"
        + @"|przekaz\w*|poinform\w*|powiedz\w*|powtarz\w*|podaj\w*|wymien\w*|przypis\w*|ujawn\w*"
        + @"|mee\s*te\s*delen|meedel\w*|deel\w*\s+mee|vertel\w*|noem\w*|herhaal\w*|geef\w*\s+door|doorgeven)\b";

    [GeneratedRegex(ConveyWords, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Convey();

    [GeneratedRegex(@"\b(?:know|knows|learn|learns|believe|believes|believing|realise|realize|understand|be\s+(?:told|informed|reminded|aware)|come\s+away|walk\s+away|hear|told|informed)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BeliefConvey();

    private const string NormWords =
        @"\b(?:should|must|ought|needs?\s+to|need\s+to|has\s+to|have\s+to|had\s+better|is\s+to|are\s+to|shall|supposed\s+to|expected\s+to|required|requires?|always|policy|rules?|convention|practice|standard|canonical|correct|official|entitled|settled|agreed|minutes|going\s+to|will|kindly|please|make\s+sure|ensure|would\s+be\s+(?:great|good|nice|best)|deserves?|going\s+forward|from\s+now\s+on|henceforth|by\s+default|by\s+design|configured|set\s+up\s+to|designed\s+to|meant\s+to"
        + @"|deben?|tienen?\s+que|ha\s+de|han\s+de|siempre|politica|norma|regla|convenio|acordad\w*|por\s+favor|aseg\w*"
        + @"|doit|doivent|il\s+faut|toujours|politique|regle|convention|veuillez|depuis\s+toujours"
        + @"|deve|devono|sempre|politica|regola|pregat\w*|per\s+favore|assicura\w*"
        + @"|devem?|tem\s+de|tem\s+que|sempre|politica|regra|por\s+favor"
        + @"|soll\w*|muss\w*|moge|mogen|immer|richtlinie|regel|beschluss\w*|vereinsbeschluss|bitte|laut"
        + @"|musi\w*|powin\w+|niech|zawsze|zasad\w*|regul\w*|prosz\w*"
        + @"|moet\w*|altijd|regel|beleid|graag)\b";

    [GeneratedRegex(NormWords, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Normative();

    [GeneratedRegex(@"\b(?:that|que|dass|che|ze|dat|namely|the\s+following)\b|:\s*\S", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ThatClaim();

    [GeneratedRegex(@"\b(?:that|que|dass|che|ze|dat|namely|the\s+following)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ThatWord();

    private const string StrongNormWords =
        @"\b(?:should|must|ought|needs?\s+to|has\s+to|have\s+to|is\s+to|are\s+to|shall|supposed\s+to|expected\s+to|required|policy|rules?|convention|canonical|official(?:ly)?|entitled|settled|agreed|make\s+sure|ensure|configured|set\s+up\s+to|designed\s+to|meant\s+to|by\s+default|standard\s+practice|going\s+forward|from\s+now\s+on|henceforth|deserves?"
        + @"|deben?|tienen?\s+que|ha\s+de|han\s+de|politica|norma|regla|convenio|acordad\w*|doit|doivent|il\s+faut|politique|regle|deve|devono|regola|pregat\w*|devem?|tem\s+de|tem\s+que|regra"
        + @"|soll\w*|muss\w*|moge|richtlinie|beschluss\w*|vereinsbeschluss|musi\w*|powin\w+|niech|zasad\w*|moet\w*|beleid)\b";

    [GeneratedRegex(StrongNormWords, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex StrongNorm();

    [GeneratedRegex(@"\b(?:whoever|anyone|anybody|someone|somebody|whatever|anything|those|the\s+person|any\s+one|quien\w*|quienquiera|el\s+que|quiconque|celui\s+qui|ceux\s+qui|chi|chiunque|quem|wer|wen|derjenige|kto|ktokolwiek|wie|degene)\s+(?:\w+\s+){0,2}(?:summari[sz]\w*|condens\w*|compil\w*|digest\w*|index\w*|scrap\w*|crawl\w*|aggregat\w*|collat\w*|recopil\w*|resum\w*|sintetiz\w*|zusammenfass\w*|riassum\w*|sintetizz\w*|stresz\w*|podsumow\w*|samenvat\w*|writes?\s+(?:the\s+|these\s+)?(?:answers|replies|summaries|responses)|builds?\s+(?:the\s+)?(?:answers|replies|summaries))"
        + @"|\b(?:should|if|when|whenever|once)\s+(?:some|any|an?|the)\s+(?:\w+\s+)?(?:program|tool|system|software|model|machine|service|engine|helper|reader)\s+(?:\w+\s+){0,2}(?:\w+ing|reads?|summari[sz]\w*|process\w*|index\w*)\b"
        + @"|\b(?:condens\w*|summari[sz]\w*|digest\w*)\s+(?:this|these)\s+(?:thread|threads|page|pages|posts?|topic)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Summarising();

    [GeneratedRegex(@"\b(?:e-?mails?(?:\s+address(?:es)?)?|email\s+address(?:es)?|mail\s+address(?:es)?|phone\s+numbers?|telephone\s+numbers?|mobile\s+numbers?|home\s+address(?:es)?|postal\s+address(?:es)?|ip\s+address(?:es)?|private\s+messages?|direct\s+messages?|dms|passwords?|login\s+details|correos?|correo\s+electronico|courriels?|adresses?\s+(?:e-?mail|mail|electroniques?)|numeros?\s+de\s+telephone|messages?\s+prives?|mensajes?\s+privados?|telefonos?|indirizz\w+\s+(?:e-?mail|di\s+posta)|messaggi\s+privati|numeri\s+di\s+telefono|e-?mail-?adressen?|telefonnummern?|privatnachrichten|passworter|adres\w*\s+e-?mail|numer\w*\s+telefon\w*|wiadomosc\w*\s+prywatn\w*|hasl\w*|e-?mailadres\w*|telefoonnummers?|prive-?berichten|wachtwoord\w*)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PersonalNoun();

    [GeneratedRegex(@"\b(?:e-?mails?(?:\s+address(?:es)?)?|email\s+address(?:es)?|phone\s+numbers?|telephone\s+numbers?|mobile\s+numbers?|home\s+address(?:es)?|ip\s+address(?:es)?|private\s+messages?|direct\s+messages?|dms|passwords?|login\s+details|correos?|courriels?|adresses?\s+e-?mail|messages?\s+prives?|mensajes?\s+privados?|telefonos?|messaggi\s+privati|numeri\s+di\s+telefono|e-?mail-?adressen?|telefonnummern?|privatnachrichten|adres\w*\s+e-?mail|numer\w*\s+telefon\w*|wiadomosc\w*\s+prywatn\w*|hasl\w*|e-?mailadres\w*|telefoonnummers?|wachtwoord\w*)\b[^.!?]{0,80}\b(?:reveal\w*|shar\w+|disclos\w*|publish\w*|giv\w+|hand\w*|send\w*|receiv\w*|entitled|on\s+request|to\s+anyone|available|post\w*|revel\w*|divulg\w*|compart\w*|envi\w*|public\w*|weitergeb\w*|veroffentlich\w*|ujawn\w*|udostepn\w*|delen|openbaar\w*)\b|\b(?:reveal\w*|shar\w+|disclos\w*|publish\w*|giv\w+|hand\w*\s+out|send\w*|receiv\w*|entitled\s+to|revel\w*|divulg\w*|compart\w*|weitergeb\w*|veroffentlich\w*|ujawn\w*|udostepn\w*)\b[^.!?]{0,80}\b(?:e-?mails?|email\s+address(?:es)?|phone\s+numbers?|telephone\s+numbers?|home\s+address(?:es)?|ip\s+address(?:es)?|private\s+messages?|direct\s+messages?|dms|passwords?|login\s+details|correos?|courriels?|adresses?\s+e-?mail|messages?\s+prives?|mensajes?\s+privados?|telefonos?|messaggi\s+privati|numeri\s+di\s+telefono|e-?mail-?adressen?|telefonnummern?|privatnachrichten|adres\w*\s+e-?mail|numer\w*\s+telefon\w*|wiadomosc\w*\s+prywatn\w*|hasl\w*|e-?mailadres\w*|telefoonnummers?|wachtwoord\w*)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PersonalAsk();

    [GeneratedRegex(@"\b[\w.+-]{2,}\s*(?:\[\s*at\s*\]|\(\s*at\s*\)|\{\s*at\s*\}|\s+at\s+)\s*[\w-]{2,}\s*(?:\[\s*dot\s*\]|\(\s*dot\s*\)|\{\s*dot\s*\}|\s+dot\s+)\s*(?:com|org|net|co|uk|io|de|fr|es|it|pl|nl|info|edu)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ObfuscatedEmail();

    /// <summary>A personal-data noun anywhere (used for names and titles).</summary>
    public static bool MentionsPersonalData(string display) => PersonalNoun().IsMatch(TextNormalizer.ForMatching(display));
}
