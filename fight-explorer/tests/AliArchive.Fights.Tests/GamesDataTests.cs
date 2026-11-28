using System.Text.Json.Nodes;
using Xunit;

namespace AliArchive.Fights.Tests;

public class GamesDataTests
{
    private static JsonObject Games => JsonNode.Parse(File.ReadAllText(Path.Combine(Repo.Root, "theme/assets/gamesdata.js")))!.AsObject();
    private static Dictionary<int, JsonNode> ByNo => Repo.Fights["fights"]!.AsArray().ToDictionary(f => (int)f!["no"]!, f => f!);

    [Fact]
    public void Games_use_only_verified_fights_with_their_verified_values()
    {
        var by = ByNo;
        foreach (var r in Games["f"]!.AsArray())
        {
            var f = by[(int)r![0]!];
            Assert.Equal("verified", (string)f["status"]!);
            Assert.Equal((string)f["fields"]!["opponent"]!["value"]!, (string)r[2]!);
            Assert.Equal((string)f["fields"]!["result"]!["value"]!, (string)r[3]!);
            Assert.Equal((string)f["fields"]!["method"]!["value"]!, (string)r[4]!);
        }
        Assert.Equal(by.Values.Count(f => (string)f["status"]! == "verified"), Games["f"]!.AsArray().Count);
    }

    [Fact]
    public void Weigh_ins_are_verified_undisputed_and_match_the_sources()
    {
        var by = ByNo;
        foreach (var w in Games["w"]!.AsArray())
        {
            var f = by[(int)w![0]!]; var fl = f["fields"]!;
            Assert.NotEqual("disputed", (string)f["status"]!);
            foreach (var (i, k) in new[] { (1, "ali_lb"), (2, "opponent_lb") })
            {
                Assert.Contains((string)fl[k]!["status"]!, new[] { "verified", "corrected" });
                Assert.Equal((double)fl[k]!["value"]!, (double)w[i]!);
            }
        }
    }

    [Fact]
    public void No_old_record_values_leak_into_unverified_fields()
    {
        var by = ByNo;
        var cols = new[] { (1, "date"), (6, "city"), (8, "record_after"), (10, "venue") };
        foreach (var r in Games["f"]!.AsArray())
            foreach (var (i, k) in cols)
                if ((string)by[(int)r![0]!]["fields"]![k]!["status"]! == "unverified") Assert.Null(r[i]);
    }
}
