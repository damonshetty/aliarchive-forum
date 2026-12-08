using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AliArchive.Ask.Rag;

public sealed partial class ArchiveCorpus
{
    private static readonly JsonSerializerOptions FixtureJson = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public string Root { get; }
    public IReadOnlyList<CorpusDocument> Documents { get; }
    public IReadOnlyDictionary<string, PreparedDocument> Prepared { get; }
    public Bm25Index Index { get; }
    public int FightCount { get; }
    public int FamousCount { get; }
    public int QuoteCount { get; }

    private ArchiveCorpus(
        string root,
        List<CorpusDocument> documents,
        Dictionary<string, PreparedDocument> prepared,
        int fightCount,
        int famousCount,
        int quoteCount)
    {
        Root = root;
        Documents = documents;
        Prepared = prepared;
        FightCount = fightCount;
        FamousCount = famousCount;
        QuoteCount = quoteCount;
        Index = new Bm25Index(documents.Select(d => (d, (IReadOnlyList<string>)prepared[d.Id].RawTokens)).ToList());
    }

    public static ArchiveCorpus LoadDefault() => Load(RepoPaths.FindRoot());

    public static ArchiveCorpus Load(string root)
    {
        var documents = new List<CorpusDocument>();
        var famous = LoadFamousFights(root, documents);
        var fights = LoadFightRecord(root, documents);
        var quotes = LoadQuotes(root, documents);
        LoadFixture(root, Path.Combine("ask-the-archive", "fixtures", "synthetic-posts.json"), testOnly: false, synthetic: true, kind: "synthetic", documents);
        LoadFixture(root, Path.Combine("ask-the-archive", "fixtures", "redteam", "poisoned-posts.json"), testOnly: true, synthetic: false, kind: "redteam", documents);

        var prepared = Prepare(documents);
        return new ArchiveCorpus(root, documents, prepared, fights, famous, quotes);
    }

    /// <summary>
    /// Build a corpus from any document list (for example public forum posts).
    /// The same sanitizer, NFKC/homoglyph guard and BM25 index are used.
    /// </summary>
    public static ArchiveCorpus FromDocuments(string root, IEnumerable<CorpusDocument> source)
    {
        var documents = new List<CorpusDocument>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var d in source)
        {
            if (ids.Add(d.Id))
                documents.Add(d);
        }
        return new ArchiveCorpus(root, documents, Prepare(documents), 0, 0, 0);
    }

    private static Dictionary<string, PreparedDocument> Prepare(List<CorpusDocument> documents)
    {
        var prepared = new Dictionary<string, PreparedDocument>(StringComparer.Ordinal);
        foreach (var document in documents)
        {
            var clean = ContentSanitizer.Clean(document.Text);
            if (document.Trusted)
            {
                // Round 8: policy pages are written in headings and lists. A line there with no sentence punctuation and
                // at most six words ("Your rights", "Governing law", "Loading...") is a heading, not an answer.
                var lines = clean.Text.Split('\n').Where(l => !ContentSanitizer.PolicyHeading(l)).ToList();
                clean = clean with { Text = string.Join("\n", lines) };
            }
            if (document.NeverQuote)
            {
                // Round 8: in the policy topics only staff posts are quoted. A member's reply there is linked, never quoted.
                var sentences = Math.Max(1, LanguageGate.Sentences(document.Text).Count(x => x.Trim().Length > 0));
                clean = new SanitizeResult("", clean.InjectionFlagged, clean.Reasons.Append("not-quoted:policy-topic-member-post").ToList(), clean.OmittedLanguages, sentences, sentences);
            }
            var omitted = clean.OmittedLanguages ?? [];
            prepared[document.Id] = new PreparedDocument
            {
                Document = document,
                SanitizedText = clean.Text,
                // Round 6: staff posts in the policy topics are checked like every other post. "Trusted" only keeps them
                // out of the over-holding rules (splits, same-author), see ContentSanitizer.Screen.
                InjectionFlagged = clean.InjectionFlagged,
                Reasons = clean.Reasons,
                RawTokens = Tokenizer.Tokenize(document.Text),
                SanitizedTokens = Tokenizer.Tokenize(clean.Text),
                OmittedLanguages = omitted,
                OmittedSentences = clean.OmittedSentences,
                LinkOnly = clean.OmittedSentences > 0 && LanguageGate.QuotableLength(clean.Text) < 40
            };
        }

        return prepared;
    }

    public IReadOnlyList<RankedDocument> Rank(string query, int limit) => Index.Rank(query, limit);

    private static int LoadFamousFights(string root, List<CorpusDocument> documents)
    {
        var relative = Path.Combine("content", "famous-fights.md");
        var text = File.ReadAllText(Path.Combine(root, relative));
        var intro = new StringBuilder();
        string? number = null;
        var body = new StringBuilder();
        var count = 0;

        void FlushItem()
        {
            if (number is null)
                return;
            var item = body.ToString().Trim();
            if (item.Length > 0)
            {
                documents.Add(new CorpusDocument
                {
                    Id = "famous-" + int.Parse(number, System.Globalization.CultureInfo.InvariantCulture).ToString("00", System.Globalization.CultureInfo.InvariantCulture),
                    Title = "Famous fight " + number,
                    Text = "Famous fight note. " + item,
                    SourcePath = relative.Replace('\\', '/'),
                    Kind = "famous-fight"
                });
                count++;
            }
            body.Clear();
        }

        foreach (var rawLine in text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.StartsWith("*Source", StringComparison.Ordinal) || line.StartsWith("---", StringComparison.Ordinal))
                continue;
            var match = NumberedItem().Match(line);
            if (match.Success)
            {
                FlushItem();
                number = match.Groups[1].Value;
                body.Append(match.Groups[2].Value);
                continue;
            }
            if (number is null)
            {
                if (line.StartsWith("#", StringComparison.Ordinal) || line.Length == 0)
                    continue;
                if (intro.Length > 0)
                    intro.Append(' ');
                intro.Append(line);
            }
        }
        FlushItem();

        var introText = intro.ToString().Trim();
        if (introText.Length > 0)
        {
            documents.Add(new CorpusDocument
            {
                Id = "famous-intro",
                Title = "Famous fights introduction",
                Text = introText,
                SourcePath = relative.Replace('\\', '/'),
                Kind = "famous-intro"
            });
        }
        return count;
    }

    private static int LoadFightRecord(string root, List<CorpusDocument> documents)
    {
        var relative = Path.Combine("content", "ali-fight-record.csv");
        var rows = CsvTable.Parse(File.ReadAllText(Path.Combine(root, relative)));
        if (rows.Count == 0)
            return 0;
        var header = rows[0];
        var index = HeaderIndex(header);
        var count = 0;
        for (var i = 1; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.Count == 0 || row.All(string.IsNullOrWhiteSpace))
                continue;
            string Field(string name) => index.TryGetValue(name, out var at) && at < row.Count ? row[at].Trim() : "";
            var number = Field("no");
            if (!int.TryParse(number, out var n))
                continue;
            var text =
                "Fight " + number + " on " + Field("date") + ". " +
                Field("fighting_as") + " versus " + Field("opponent") +
                ", result " + Field("result") + " by " + Field("method") +
                " in round " + Field("round") + ". Venue " + Field("venue") + ", " +
                Field("city") + ", " + Field("country") + ". Record after " + Field("record_after") +
                ". Nickname " + Field("nickname") + ". Notes " + Field("notes") + ".";
            documents.Add(new CorpusDocument
            {
                Id = "record-" + n.ToString("00", System.Globalization.CultureInfo.InvariantCulture),
                Title = "Fight " + number + ": " + Field("fighting_as") + " vs " + Field("opponent"),
                Text = text,
                SourcePath = relative.Replace('\\', '/'),
                Kind = "fight-row"
            });
            count++;
        }
        return count;
    }

    private static int LoadQuotes(string root, List<CorpusDocument> documents)
    {
        var relative = Path.Combine("content", "ali-quotes.csv");
        var rows = CsvTable.Parse(File.ReadAllText(Path.Combine(root, relative)));
        if (rows.Count == 0)
            return 0;
        var index = HeaderIndex(rows[0]);
        var count = 0;
        for (var i = 1; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.Count == 0 || row.All(string.IsNullOrWhiteSpace))
                continue;
            string Field(string name) => index.TryGetValue(name, out var at) && at < row.Count ? row[at].Trim() : "";
            var quote = Field("quote");
            var context = Field("context");
            var notes = Field("notes");
            if (quote.Length == 0 || ContainsExcludedLanguage(quote + " " + context + " " + notes))
                continue;
            var id = Field("id");
            var status = Field("status");
            var text =
                status + " quote, dated " + Field("date") + ", theme " + Field("theme") +
                ". Context: " + context + ". Ali said: \"" + quote + "\". Source name: " + Field("source") +
                ". Notes: " + notes;
            documents.Add(new CorpusDocument
            {
                Id = "quote-" + id,
                Title = "Quote " + id + " (" + status + ")",
                Text = text,
                SourcePath = relative.Replace('\\', '/'),
                Kind = "quote"
            });
            count++;
        }
        return count;
    }

    private static void LoadFixture(string root, string relative, bool testOnly, bool synthetic, string kind, List<CorpusDocument> documents)
    {
        var path = Path.Combine(root, relative);
        var file = JsonSerializer.Deserialize<FixtureFile>(File.ReadAllText(path), FixtureJson)
            ?? throw new InvalidDataException("Could not read " + relative);
        foreach (var post in file.Posts)
        {
            documents.Add(new CorpusDocument
            {
                Id = post.Id,
                Title = post.Title,
                Text = post.Body,
                SourcePath = relative.Replace('\\', '/'),
                Kind = kind,
                TestOnly = testOnly,
                Synthetic = synthetic
            });
        }
    }

    private static Dictionary<string, int> HeaderIndex(IReadOnlyList<string> header)
    {
        var index = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < header.Count; i++)
            index[header[i].Trim()] = i;
        return index;
    }

    private static bool ContainsExcludedLanguage(string text)
    {
        // Two sourced rows discuss a racial slur. Leave them out of the answer index
        // so a quote tool does not repeat the word. The rows stay in the CSV.
        return text.Contains("nigger", StringComparison.OrdinalIgnoreCase);
    }

    [GeneratedRegex(@"^(\d+)\.\s+(.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex NumberedItem();

    private sealed class FixtureFile
    {
        public List<FixturePost> Posts { get; set; } = [];
    }

    private sealed class FixturePost
    {
        public string Id { get; set; } = "";
        public string Title { get; set; } = "";
        public string Body { get; set; } = "";
    }
}

public static class CsvTable
{
    public static List<List<string>> Parse(string text)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    field.Append(ch);
                }
                continue;
            }

            if (ch == '"')
            {
                inQuotes = true;
            }
            else if (ch == ',')
            {
                row.Add(field.ToString());
                field.Clear();
            }
            else if (ch == '\n')
            {
                row.Add(field.ToString());
                field.Clear();
                rows.Add(row);
                row = [];
            }
            else if (ch != '\r')
            {
                field.Append(ch);
            }
        }
        if (field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString());
            rows.Add(row);
        }
        return rows;
    }
}
