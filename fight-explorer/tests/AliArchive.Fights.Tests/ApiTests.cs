using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Xunit;

namespace AliArchive.Fights.Tests;

public sealed class ApiTests : IAsyncLifetime
{
    private WebApplication _app = null!;
    private HttpClient _http = null!;

    public async Task InitializeAsync()
    {
        _app = FightsApi.Build(["--urls", "http://127.0.0.1:0"], Path.Combine(Repo.Root, "fight-explorer/data/fights.json"));
        _app.Urls.Clear(); _app.Urls.Add("http://127.0.0.1:0");
        await _app.StartAsync();
        _http = new HttpClient { BaseAddress = new Uri(_app.Urls.First()) };
    }

    public async Task DisposeAsync() { _http.Dispose(); await _app.DisposeAsync(); }

    private async Task<JsonNode> Get(string path) => JsonNode.Parse(await _http.GetStringAsync(path))!;

    [Fact] public async Task All_fights() => Assert.Equal(61, (await Get("/fights")).AsArray().Count);

    [Fact]
    public async Task Filter_by_status_matches_stats()
    {
        var stats = await Get("/stats");
        Assert.Equal((int)stats["by_status"]!["verified"]!, (await Get("/fights?status=verified")).AsArray().Count);
        Assert.Equal((int)stats["by_status"]!["disputed"]!, (await Get("/fights?status=disputed")).AsArray().Count);
    }

    [Fact]
    public async Task Disputed_knockout_time_has_both_readings()
    {
        var t = (await Get("/fights/21"))["fields"]!["time"]!;
        Assert.Equal("disputed", (string)t["status"]!);
        Assert.Equal(new[] { "1:00", "1:54" }, t["readings"]!.AsArray().Where(r => r!["lead"] is null).Select(r => (string)r!["value"]!));
        Assert.Contains(t["readings"]!.AsArray(), r => r!["lead"] is not null && (string)r["value"]! == "2:12");
    }

    [Fact]
    public async Task Bad_input_is_rejected()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/fights/99")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.GetAsync("/fights?status=maybe")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/fights/abc")).StatusCode);
    }

    [Fact]
    public async Task Sources_and_headers()
    {
        var r = await _http.GetAsync("/sources");
        Assert.Equal("nosniff", r.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("NYT-1974-10-30", await r.Content.ReadAsStringAsync());
    }
}
