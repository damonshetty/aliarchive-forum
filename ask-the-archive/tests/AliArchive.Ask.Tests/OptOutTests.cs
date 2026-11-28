using System.Net;
using System.Text;
using System.Text.Json;
using AliArchive.Ask.Api;
using AliArchive.Ask.Forum;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;

namespace AliArchive.Ask.Tests;

public class OptOutTests
{
    private static DiscourseSync Client(FakeForum f) =>
        new(new HttpClient(f), new SyncOptions { BaseUrl = "https://forum.test", OptOutFieldId = 1 }, (_, _) => Task.CompletedTask);

    [Fact]
    public async Task Full_sync_leaves_out_opted_out_members_entirely()
    {
        var f = FakeForum.Standard();
        f.OptOutField["fan_b"] = "true";
        var (snap, stats) = await Client(f).FullSyncAsync(null);
        Assert.DoesNotContain(snap.Posts, p => p.Username == "fan_b");   // not even stored
        Assert.Equal(["fan_b"], snap.OptedOut);
        Assert.Equal(1, stats.Excluded["opted-out"]);
    }

    [Fact]
    public async Task Resync_respects_a_choice_made_since_the_last_sync()
    {
        var f = FakeForum.Standard();
        var (first, _) = await Client(f).FullSyncAsync(null);
        Assert.Contains(first.Posts, p => p.Username == "fan_a");
        f.OptOutField["fan_a"] = "true";
        var (second, _) = await Client(f).FullSyncAsync(first);
        Assert.DoesNotContain(second.LivePosts(), p => p.Username == "fan_a");
        f.OptOutField["fan_a"] = "false";                                  // opts back in
        var (third, _) = await Client(f).FullSyncAsync(second);
        Assert.Contains(third.LivePosts(), p => p.Username == "fan_a");
    }

    [Fact]
    public async Task Profile_read_failure_keeps_the_previous_opt_out()
    {
        var f = FakeForum.Standard();
        f.OptOutField["fan_a"] = "true";
        var (first, _) = await Client(f).FullSyncAsync(null);
        f.Override = p => p.StartsWith("/u/fan_a") ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) : null;
        var (second, _) = await Client(f).FullSyncAsync(first);
        Assert.DoesNotContain(second.LivePosts(), p => p.Username == "fan_a");
    }

    [Fact]
    public async Task Ignored_when_no_field_is_configured()
    {
        var f = FakeForum.Standard();
        f.OptOutField["fan_a"] = "true";
        var (snap, _) = await SyncTests.Client(f).FullSyncAsync(null);
        Assert.Contains(snap.Posts, p => p.Username == "fan_a");
        Assert.DoesNotContain(f.Requests, r => r.StartsWith("/u/"));
    }

    [Theory]
    [InlineData("user_updated", "{\"user\":{\"username\":\"Fan_A\",\"user_fields\":{\"1\":\"true\"}}}", "opted-out", false)]
    [InlineData("user_updated", "{\"user\":{\"username\":\"fan_a\",\"user_fields\":{\"1\":true}}}", "opted-out", false)]
    [InlineData("user_anonymized", "{\"user\":{\"username\":\"fan_a\",\"user_fields\":{}}}", "opted-out", false)]
    [InlineData("user_updated", "{\"user\":{\"username\":\"fan_a\",\"user_fields\":{\"1\":\"false\"}}}", "ignored", true)]
    [InlineData("user_updated", "{\"user\":{\"username\":\"fan_a\"}}", "ignored", true)]
    public async Task User_webhook_removes_posts_immediately(string ev, string body, string action, bool stillThere)
    {
        var (snap, _) = await SyncTests.Client(FakeForum.Standard()).FullSyncAsync(null);
        var o = WebhookEvents.Apply(snap, ev, JsonDocument.Parse(body).RootElement, DateTimeOffset.UtcNow, optOutFieldId: 1);
        Assert.Equal(action, o.Action);
        Assert.Equal(stillThere, o.Snapshot.LivePosts().Any(p => p.Username == "fan_a"));
    }

    [Fact]
    public async Task Opted_out_member_does_not_come_back_through_a_topic_refetch()
    {
        var f = FakeForum.Standard();
        var c = SyncTests.Client(f);
        var (snap, _) = await c.FullSyncAsync(null);
        snap = WebhookEvents.OptOut(snap, "fan_a");
        var (posts, _) = await c.FetchTopicAsync(10, null);
        var after = WebhookEvents.ReplaceTopic(snap, 10, posts, DateTimeOffset.UtcNow);
        Assert.DoesNotContain(after.Posts, p => p.Username == "fan_a");
    }

    [Fact]
    public async Task Signed_user_webhook_over_http_removes_the_members_quotes()
    {
        var forum = FakeForum.Standard();
        var (snap, _) = await SyncTests.Client(forum).FullSyncAsync(null);
        var app = AskApi.Build(["--urls", "http://127.0.0.1:0"], new AskSettings { WebhookSecret = "t", ResyncMinutes = 0, OptOutFieldId = 1 }, snap, forum);
        await app.StartAsync();
        var url = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        using var http = new HttpClient { BaseAddress = new Uri(url + "/ask-api/") };
        async Task<string> Ask() => await (await http.PostAsync("ask", new StringContent("{\"question\":\"Where was the Rumble in the Jungle held?\"}", Encoding.UTF8, "application/json"))).Content.ReadAsStringAsync();
        Assert.Contains("fan_a", await Ask());
        var body = "{\"user\":{\"username\":\"fan_a\",\"user_fields\":{\"1\":\"true\"}}}";
        var req = new HttpRequestMessage(HttpMethod.Post, "webhook") { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        req.Headers.Add("X-Discourse-Event", "user_updated");
        req.Headers.Add(WebhookSignature.Header, WebhookSignature.Sign("t", Encoding.UTF8.GetBytes(body)));
        Assert.Equal(HttpStatusCode.OK, (await http.SendAsync(req)).StatusCode);
        Assert.DoesNotContain("fan_a", await Ask());
        await app.StopAsync(); await app.DisposeAsync();
    }
}
