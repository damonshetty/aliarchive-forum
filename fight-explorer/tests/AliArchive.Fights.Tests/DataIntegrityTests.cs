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
            Assert.All(readings, r => Assert.NotEmpty(r!["cites"]!.AsArray()));
        }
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
            Assert.Empty(r![12]!.AsArray());
    }
}
