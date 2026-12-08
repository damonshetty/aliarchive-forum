using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AliArchive.Ask.Api;
using AliArchive.Ask.Forum;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;

namespace AliArchive.Ask.Tests;

/// <summary>End-to-end over real HTTP on 127.0.0.1, with the fake forum behind it. No outside network.</summary>
public sealed class ApiTests : IAsyncLifetime
{
    private const string Secret = "test-only-webhook-secret";
    private WebApplication _app = null!;
    private HttpClient _http = null!;
    private readonly FakeForum _forum = FakeForum.Standard();

    public async Task InitializeAsync()
    {
        var (snap, _) = await SyncTests.Client(_forum).FullSyncAsync(null);
        var settings = new AskSettings { ForumBase = "https://forum.test", WebhookSecret = Secret, ResyncMinutes = 0, AsksPerMinute = 5 };
        _app = AskApi.Build(["--urls", "http://127.0.0.1:0"], settings, snap, _forum);
        await _app.StartAsync();
        var url = _app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        _http = new HttpClient { BaseAddress = new Uri(url + "/ask-api/") };
    }

    public async Task DisposeAsync() { _http.Dispose(); await _app.StopAsync(); await _app.DisposeAsync(); }

    private async Task<JsonElement> Ask(string q)
    {
        var r = await _http.PostAsJsonAsync("ask", new { question = q });
        r.EnsureSuccessStatusCode();
        return await r.Content.ReadFromJsonAsync<JsonElement>();
    }

    private Task<HttpResponseMessage> Hook(string ev, string body, string? secret = Secret)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, "webhook") { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        req.Headers.Add("X-Discourse-Event", ev);
        if (secret is not null) req.Headers.Add(WebhookSignature.Header, WebhookSignature.Sign(secret, Encoding.UTF8.GetBytes(body)));
        return _http.SendAsync(req);
    }

    [Fact]
    // Round 9 (the owner's link design): was Answers_quote_members_posts_with_topic_links. Nothing is quoted now; the
    // answer is fixed wording plus a generic link to each post.
    public async Task Answers_link_members_posts_without_quoting_them()
    {
        var a = await Ask("Where was the Rumble in the Jungle held?");
        Assert.Equal("answered", a.GetProperty("outcome").GetString());
        Assert.Equal(0, a.GetProperty("citations").GetArrayLength());
        var l = a.GetProperty("links")[0];
        Assert.StartsWith("https://forum.test/t/10/", l.GetProperty("url").GetString());
        // Round 9 review must-fix: the synced topic has slug "topic-10" (built from its title); it is in no field.
        Assert.Matches(@"^https://forum\.test/t/10/\d+$", l.GetProperty("url").GetString());
        Assert.DoesNotContain("topic-10", a.GetRawText());
        Assert.DoesNotContain("Rumble in the Jungle", a.GetRawText().Replace("Where was the Rumble in the Jungle held?", ""));
        Assert.Equal(ForumView.PostLabel, l.GetProperty("label").GetString());
        Assert.Equal(ForumView.HiddenUser, l.GetProperty("username").GetString());
        Assert.Equal(ForumView.HiddenTitle, l.GetProperty("title").GetString());
        Assert.StartsWith("I found ", a.GetProperty("message").GetString());
        Assert.Contains("not quoted", a.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Weak_evidence_says_it_could_not_find_it()
    {
        var a = await Ask("What colour were Liston's gloves in Lewiston?");
        Assert.Equal(ForumAnswerText.NotFound, a.GetProperty("message").GetString());
        Assert.Equal(0, a.GetProperty("citations").GetArrayLength());
    }

    [Fact]
    public async Task Staff_pm_and_unlisted_content_is_never_cited()
    {
        var a = await Ask("Kinshasa secret plan staff private message unlisted draft");
        foreach (var c in a.GetProperty("citations").EnumerateArray().Concat(a.GetProperty("links").EnumerateArray()))
            Assert.DoesNotMatch("/(20|30|40)/", c.GetProperty("url").GetString()!);
    }

    [Fact]
    public async Task Signed_post_destroyed_webhook_removes_the_post_from_answers()
    {
        var before = await Ask("rope-a-dope Foreman knockout eighth round");
        Assert.Contains(before.GetProperty("links").EnumerateArray(), c => c.GetProperty("url").GetString()!.EndsWith("/10/2"));
        var r = await Hook("post_destroyed", "{\"post\":{\"id\":101,\"topic_id\":10}}");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var after = await Ask("rope-a-dope Foreman knockout eighth round");
        Assert.DoesNotContain(after.GetProperty("links").EnumerateArray(), c => c.GetProperty("url").GetString()!.EndsWith("/10/2"));
    }

    [Fact]
    public async Task Unsigned_or_wrongly_signed_webhooks_are_rejected()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Hook("post_destroyed", "{\"post\":{\"id\":100,\"topic_id\":10}}", secret: null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Hook("post_destroyed", "{\"post\":{\"id\":100,\"topic_id\":10}}", secret: "wrong")).StatusCode);
        var a = await Ask("Where was the Rumble in the Jungle held?");
        Assert.Equal("answered", a.GetProperty("outcome").GetString());
    }

    [Fact]
    public async Task Rejects_empty_and_overlong_questions()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.PostAsJsonAsync("ask", new { question = "" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.PostAsJsonAsync("ask", new { question = new string('a', 301) })).StatusCode);
    }

    [Fact]
    public async Task Rate_limits_per_client_and_sets_safe_headers()
    {
        var codes = new List<HttpStatusCode>();
        for (var i = 0; i < 8; i++)
            codes.Add((await _http.PostAsJsonAsync("ask", new { question = "Thrilla in Manila" })).StatusCode);
        Assert.Contains(HttpStatusCode.TooManyRequests, codes);
        var h = await _http.GetAsync("health");
        Assert.Equal("nosniff", h.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("noindex, nofollow", h.Headers.GetValues("X-Robots-Tag").Single());
        var health = await h.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("retrieval-only", health.GetProperty("mode").GetString());
    }
}

public class NoSecretTests
{
    [Fact]
    public async Task Webhook_is_off_without_a_secret()
    {
        var app = AskApi.Build(["--urls", "http://127.0.0.1:0"], new AskSettings { ResyncMinutes = 0 }, ForumSnapshot.Empty("https://forum.test"), new FakeForum());
        await app.StartAsync();
        var url = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        using var http = new HttpClient();
        var r = await http.PostAsync(url + "/ask-api/webhook", new StringContent("{}"));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, r.StatusCode);
        await app.StopAsync(); await app.DisposeAsync();
    }
}
