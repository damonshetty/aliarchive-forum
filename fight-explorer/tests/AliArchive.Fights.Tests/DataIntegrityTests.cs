using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Xunit;

namespace AliArchive.Fights.Tests;

public static class Repo
{
    public static readonly string Root = Find();
    private static string Find()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "fight-explorer", "data", "fights.json"))) return d.FullName;
        throw new InvalidOperationException("repo root not found");
    }
    public static JsonObject Fights => JsonNode.Parse(File.ReadAllText(Path.Combine(Root, "fight-explorer/data/fights.json")))!.AsObject();
    public static IEnumerable<(int No, string Field, JsonObject F)> Fields()
    {
        foreach (var f in Fights["fights"]!.AsArray())
            foreach (var kv in f!["fields"]!.AsObject())
                yield return ((int)f["no"]!, kv.Key, kv.Value!.AsObject());
    }
    public static IEnumerable<JsonObject> Cites(JsonObject field) =>
        field["cites"]!.AsArray().Select(c => c!.AsObject())
            .Concat((field["readings"]?.AsArray() ?? new JsonArray()).SelectMany(r => r!["cites"]!.AsArray().Select(c => c!.AsObject())));
}

public class DataIntegrityTests
{
    private static readonly string[] Core = ["date", "opponent", "result", "method", "round", "city"];
    private static readonly string[] Weights = ["ali_lb", "opponent_lb"];

    [Fact]
    public void Sixty_one_fights_numbered_1_to_61_with_a_56_5_record()
    {
        var f = Repo.Fights["fights"]!.AsArray();
        Assert.Equal(Enumerable.Range(1, 61), f.Select(x => (int)x!["no"]!));
        var results = f.Select(x => (string?)x!["fields"]!["result"]!["value"]).ToList();
        Assert.Equal(56, results.Count(r => r == "W"));
        Assert.Equal(5, results.Count(r => r == "L"));
    }

    [Fact]
    public void Every_checked_field_cites_a_known_source_with_a_short_quote()
    {
        var sources = Repo.Fights["sources"]!.AsObject();
        foreach (var (no, field, f) in Repo.Fields())
        {
            var status = (string)f["status"]!;
            var cites = Repo.Cites(f).ToList();
            if (status == "unverified") { Assert.Empty(cites); continue; }
            Assert.True(cites.Count > 0, $"#{no} {field}: {status} without a citation");
            foreach (var c in cites)
            {
                Assert.True(sources.ContainsKey((string)c["source"]!), $"#{no} {field}: unknown source {c["source"]}");
                var q = (string)c["quote"]!;
                Assert.InRange(q.Length, 8, 300);
            }
        }
    }

    [Theory]
    [InlineData(7, "Winchester, Nevada")]
    [InlineData(60, "Paradise, Nevada")]
    public void Las_Vegas_datelines_keep_the_towns_name_and_are_not_corrections(int no, string town)
    {
        var city = Repo.Fields().Single(x => x.No == no && x.Field == "city").F;
        Assert.Equal("verified", (string)city["status"]!);
        Assert.Equal(town, (string)city["value"]!);
        Assert.Equal("dateline: Las Vegas", (string)city["derived"]!);
    }

    [Fact]
    public void Aggregators_are_never_cited()
    {
        var bad = new Regex(@"wikipedia\.org|boxrec\.com|wikidata|fandom\.com|ranker\.com|britannica", RegexOptions.IgnoreCase);
        foreach (var kv in Repo.Fights["sources"]!.AsObject())
            Assert.False(bad.IsMatch((string)kv.Value!["url"]!), $"{kv.Key} is an aggregator");
    }

    [Fact]
    public void Disputed_fields_show_every_reading_with_its_own_source_and_no_single_value()
    {
        var disputed = Repo.Fields().Where(x => (string)x.F["status"]! == "disputed").ToList();
        Assert.NotEmpty(disputed);
        foreach (var (no, field, f) in disputed)
        {
            Assert.Null(f["value"]);
            var readings = f["readings"]!.AsArray();
            Assert.True(readings.Count >= 2, $"#{no} {field}: a dispute needs two readings");
            Assert.Equal(readings.Count, readings.Select(r => r!["value"]!.ToJsonString()).Distinct().Count());
            // Every reading has its own source, except the old record's value, which is shown (marked lead) but never counts as one.
            Assert.Contains(readings, r => r!["lead"] is null);
            foreach (var r in readings)
                if (r!["lead"] is not null) { Assert.Empty(r["cites"]!.AsArray()); Assert.Equal(f["lead"]!.ToJsonString(), r["value"]!.ToJsonString()); }
                else Assert.NotEmpty(r["cites"]!.AsArray());
        }
    }

    private static bool Qualifies(JsonObject sources, JsonObject cite)
    {
        var s = sources[(string)cite["source"]!]!;
        return ((string)s["kind"]!).StartsWith("contemporary") && (string)s["read"]! == "full text";
    }

    [Fact]
    public void Verified_means_a_contemporary_source_read_in_full()
    {
        var sources = Repo.Fights["sources"]!.AsObject();
        foreach (var (no, field, f) in Repo.Fields())
        {
            var st = (string)f["status"]!;
            var cites = f["cites"]!.AsArray().Select(c => c!.AsObject()).ToList();
            if (st is "verified" or "corrected")
                Assert.True(cites.Any(c => Qualifies(sources, c)), $"#{no} {field} is {st} without a contemporary full-text source");
            if (st == "partial")
            {
                Assert.False(cites.Any(c => Qualifies(sources, c)), $"#{no} {field}: partial although a qualifying source is cited");
                Assert.NotNull(f["why_partial"]);
            }
        }
    }

    [Theory]
    [InlineData(1)] [InlineData(51)] [InlineData(58)] [InlineData(59)]
    public void Fights_on_later_or_excerpt_only_sources_are_not_verified(int no)
    {
        var fight = Repo.Fights["fights"]!.AsArray().Single(f => (int)f!["no"]! == no)!;
        Assert.Equal("partial", (string)fight["status"]!);
    }

    [Fact]
    public void Cooper_I_time_is_disputed_and_its_other_fields_are_partial()
    {
        var f = Repo.Fights["fights"]!.AsArray().Single(x => (int)x!["no"]! == 19)!["fields"]!;
        Assert.Equal("disputed", (string)f["time"]!["status"]!);
        Assert.Contains(f["time"]!["readings"]!.AsArray(), r => (string)r!["value"]! == "1:15");
        foreach (var k in new[] { "date", "result", "method", "round", "venue" }) Assert.Equal("partial", (string)f[k]!["status"]!);
    }

    [Fact]
    public void Every_source_says_how_it_was_read_and_when()
    {
        foreach (var kv in Repo.Fights["sources"]!.AsObject())
        {
            Assert.Contains((string)kv.Value!["read"]!, new[] { "full text", "excerpt", "abstract" });
            Assert.Matches(@"^\d{4}-\d{2}-\d{2}$", (string)kv.Value!["checked"]!);
        }
    }

    [Fact]
    public void Holmes_loss_and_stoppage_are_verified_but_method_and_round_are_disputed_with_all_three_readings()
    {
        var sources = Repo.Fights["sources"]!.AsObject();
        var fight = Repo.Fights["fights"]!.AsArray().Single(x => (int)x!["no"]! == 60)!;
        var holmes = fight["fields"]!;
        Assert.Equal("disputed", (string)fight["status"]!);
        Assert.Equal("verified", (string)holmes["result"]!["status"]!);
        Assert.Equal("L", (string)holmes["result"]!["value"]!);
        Assert.Equal("disputed", (string)holmes["method"]!["status"]!);
        Assert.Equal("disputed", (string)holmes["round"]!["status"]!);
        var quotes = holmes["method"]!["readings"]!.AsArray().SelectMany(r => r!["cites"]!.AsArray()).Select(c => (string)c!["quote"]!).ToList();
        Assert.Contains(quotes, q => q.Contains("unable to answer the bell for the 11th"));
        Assert.Contains(quotes, q => q.Contains("11th-round knockout"));
        Assert.Contains(quotes, q => q.Contains("TKO After Round 10"));
        Assert.Equal(new[] { "10/15", "11/15" }, holmes["round"]!["readings"]!.AsArray().Select(r => (string)r!["value"]!).Order().ToArray());
        Assert.Contains(holmes["round"]!["readings"]!.AsArray(), r => (string)r!["value"]! == "10/15"
            && r["cites"]!.AsArray().Any(c => (string)c!["source"]! == "WP-1980-10-03"));
        foreach (var (no, field, f) in Repo.Fields().Where(x => x.F["convention"] is not null))
            Assert.False(string.IsNullOrWhiteSpace((string?)f["note"]), $"#{no} {field}: convention without a note");
        foreach (var (no, field, f) in Repo.Fields().Where(x => x.F["differs"] is not null))
            Assert.All(f["differs"]!.AsArray(), c => Assert.True(sources.ContainsKey((string)c!["source"]!)));
    }

    [Fact]
    public void Provenance_lines_have_no_double_full_stops()
    {
        var rows = JsonNode.Parse(File.ReadAllText(Path.Combine(Repo.Root, "theme/assets/explorerdata.js")))!.AsArray();
        foreach (var r in rows)
            foreach (var p in r![12]!.AsArray())
                Assert.DoesNotContain("..", (string)p!["line"]!);
    }

    [Fact]
    public void New_Yorker_piece_is_dated_by_its_3_March_1962_print_issue()
    {
        var s = Repo.Fights["sources"]!["NYER-1962-03-03"]!;
        Assert.Equal("1962-03-03", (string)s["published"]!);
        Assert.Contains("/magazine/1962/03/03/", (string)s["url"]!);
    }

    [Fact]
    public void Explorer_lines_show_how_each_source_was_read_with_quote_and_link()
    {
        var rows = JsonNode.Parse(File.ReadAllText(Path.Combine(Repo.Root, "theme/assets/explorerdata.js")))!.AsArray();
        foreach (var r in rows)
            foreach (var p in r![12]!.AsArray())
                foreach (var c in p!["cites"]!.AsArray())
                {
                    Assert.Contains((string)c!["read"]!, new[] { "full text", "excerpt", "abstract" });
                    Assert.Matches(@"^\d{1,2} [A-Z][a-z]{2} \d{4}$", (string)c["checked"]!);
                    Assert.StartsWith("https://", (string)c["url"]!);
                    Assert.False(string.IsNullOrWhiteSpace((string?)c["quote"]));
                }
    }

    [Fact]
    public void Wikipedia_derived_values_carry_the_CC_BY_SA_credit()
    {
        var js = File.ReadAllText(Path.Combine(Repo.Root, "theme/javascripts/discourse/api-initializers/aa-explorer.js"));
        Assert.Contains("CC BY-SA 4.0", js);
        Assert.Contains("https://creativecommons.org/licenses/by-sa/4.0/", js);
        const string rev = "https://en.wikipedia.org/w/index.php?title=Boxing_career_of_Muhammad_Ali&oldid=1376342853#Professional_boxing_record";
        Assert.Contains(rev, js);                                  // the exact revision, not the live article
        Assert.Contains("Professional boxing record", js);         // names the table
        Assert.Equal(rev, (string)Repo.Fights["credit"]!["source_url"]!);
        Assert.Equal("CC BY-SA 4.0", (string)Repo.Fights["credit"]!["licence"]!);
    }

    [Fact]
    public void Corrected_fields_differ_from_the_old_record_and_keep_it_visible()
    {
        foreach (var (no, field, f) in Repo.Fields().Where(x => (string)x.F["status"]! == "corrected"))
            Assert.NotEqual(f["lead"]?.ToJsonString(), f["value"]?.ToJsonString());
    }

    [Fact]
    public void Fight_status_follows_its_fields()
    {
        foreach (var fight in Repo.Fights["fights"]!.AsArray())
        {
            var fl = fight!["fields"]!.AsObject();
            var st = (string)fight["status"]!;
            var all = fl.Select(kv => (string)kv.Value!["status"]!).ToList();
            var key = Core.Concat(Weights).Select(k => (string)fl[k]!["status"]!).ToList();
            var expected = all.Contains("disputed") ? "disputed"
                : key.All(s => s is "verified" or "corrected") ? "verified"
                : fl.Any(kv => kv.Value!["cites"]!.AsArray().Count > 0) ? "partial" : "unverified";
            Assert.Equal(expected, st);
        }
    }

    [Fact]
    public void Verified_weights_are_plausible_heavyweight_figures()
    {
        foreach (var (no, field, f) in Repo.Fields().Where(x => Weights.Contains(x.Field) && (string)x.F["status"]! is "verified" or "corrected"))
            Assert.InRange((double)f["value"]!, 175, 260);
    }

    [Fact]
    public void Stats_match_the_fights()
    {
        var d = Repo.Fights;
        var by = d["stats"]!["by_status"]!.AsObject();
        foreach (var s in new[] { "verified", "partial", "disputed", "unverified" })
            Assert.Equal((int)by[s]!, d["fights"]!.AsArray().Count(f => (string)f!["status"]! == s));
    }

    [Fact]
    public void Explorer_asset_matches_the_sourced_record()
    {
        var js = File.ReadAllText(Path.Combine(Repo.Root, "theme/assets/explorerdata.js"));
        var rows = JsonNode.Parse(js)!.AsArray();
        var fights = Repo.Fights["fights"]!.AsArray();
        Assert.Equal(61, rows.Count);
        for (var i = 0; i < 61; i++)
        {
            var r = rows[i]!.AsArray(); var f = fights[i]!;
            Assert.Equal(((string)f["status"]!)[..1], (string)r[11]!);
            foreach (var (col, field) in new[] { (3, "result"), (4, "method") })
                if ((string)f["fields"]![field]!["status"]! is "verified" or "corrected")
                    Assert.Equal((string)f["fields"]![field]!["value"]!, (string)r[col]!);
            if ((string)f["status"]! != "unverified") Assert.NotEmpty(r[12]!.AsArray());
        }
    }

    [Fact]
    public void Unverified_fields_never_claim_a_source_in_the_explorer()
    {
        var rows = JsonNode.Parse(File.ReadAllText(Path.Combine(Repo.Root, "theme/assets/explorerdata.js")))!.AsArray();
        foreach (var r in rows.Where(r => (string)r![11]! == "u"))
            Assert.All(r![12]!.AsArray(), p => { Assert.Empty(p!["cites"]!.AsArray()); Assert.True((bool)p["lead"]!); });
    }
}
