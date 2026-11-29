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
        new(new HttpClient(f), new SyncOptions { BaseUrl = "https://forum.test", OptOutFieldId = 1, ApiKey = "test-key" }, (_, _) => Task.CompletedTask);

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

    // ---- Round 2: the field is hidden on public profiles, so it is read with a read-only key ----
    [Fact]
    public async Task Hidden_field_is_read_with_the_key_and_the_key_goes_only_to_profile_reads()
    {
        var f = FakeForum.Standard();
        f.OptOutField["fan_b"] = "true";
        var (snap, _) = await Client(f).FullSyncAsync(null);
        Assert.Equal(["fan_b"], snap.OptedOut);
        Assert.All(f.KeySeen.Where(k => k.Key is not null), k => Assert.StartsWith("/u/", k.Path));
        Assert.Contains(f.KeySeen, k => k.Path.StartsWith("/u/") && k.Key == "test-key");
        Assert.DoesNotContain(f.KeySeen, k => !k.Path.StartsWith("/u/") && k.Key is not null);
    }

    [Fact]
    public async Task Without_a_key_the_sync_does_not_run_when_an_opt_out_field_is_configured()
    {
        var f = FakeForum.Standard();
        var sync = new DiscourseSync(new HttpClient(f), new SyncOptions { BaseUrl = "https://forum.test", OptOutFieldId = 1 }, (_, _) => Task.CompletedTask);
        var (snap, stats) = await sync.FullSyncAsync(null);
        Assert.True(stats.KeepPrevious);
        Assert.NotNull(stats.Reason);
        Assert.Empty(snap.Posts);
        Assert.Empty(f.Requests);          // nothing was even fetched
    }

    [Fact]
    public async Task A_wrong_key_leaves_everyone_out_not_in()
    {
        var f = FakeForum.Standard();
        f.RequiredKey = "the-real-key";
        var (snap, stats) = await Client(f).FullSyncAsync(null);   // client sends "test-key": the forum hides the field
        Assert.Empty(snap.LivePosts());
        Assert.True(stats.OptOutUnreadable > 0);
        Assert.NotEmpty(snap.OptedOut);
    }

    [Fact]
    public async Task The_key_is_not_sent_over_plain_http()
    {
        var f = FakeForum.Standard();
        var sync = new DiscourseSync(new HttpClient(f), new SyncOptions { BaseUrl = "http://forum.test", OptOutFieldId = 1, ApiKey = "test-key" }, (_, _) => Task.CompletedTask);
        var (snap, _) = await sync.FullSyncAsync(null);
        Assert.DoesNotContain(f.KeySeen, k => k.Key is not null);
        Assert.Empty(snap.LivePosts());     // field unreadable, so fail closed
    }

    [Fact]
    public async Task Never_read_member_is_left_out_when_the_profile_read_fails()
    {
        var f = FakeForum.Standard();
        f.Override = p => p.StartsWith("/u/") ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) : null;
        var (snap, stats) = await Client(f).FullSyncAsync(null);
        Assert.Empty(snap.LivePosts());
        Assert.True(stats.OptOutUnreadable > 0);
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
    [InlineData("user_updated", "{\"user\":{\"username\":\"fan_a\"}}", "field-not-in-payload", true)]
    [InlineData("user_updated", "{\"user\":{\"username\":\"fan_a\",\"user_fields\":{\"2\":\"x\"}}}", "field-not-in-payload", true)]
    [InlineData("user_updated", "{\"user\":{\"username\":\"fan_a\",\"user_fields\":{\"1\":null}}}", "ignored", true)]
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
    // Round 9: names are never shown, so the opted-out member's post is identified by its link (/10/1, post 100 by fan_a).
    public async Task Signed_user_webhook_over_http_removes_the_members_posts()
    {
        var forum = FakeForum.Standard();
        var (snap, _) = await SyncTests.Client(forum).FullSyncAsync(null);
        var app = AskApi.Build(["--urls", "http://127.0.0.1:0"], new AskSettings { WebhookSecret = "t", ResyncMinutes = 0, OptOutFieldId = 1 }, snap, forum);
        await app.StartAsync();
        var url = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        using var http = new HttpClient { BaseAddress = new Uri(url + "/ask-api/") };
        async Task<string> Ask() => await (await http.PostAsync("ask", new StringContent("{\"question\":\"Where was the Rumble in the Jungle held?\"}", Encoding.UTF8, "application/json"))).Content.ReadAsStringAsync();
        var first = await Ask();
        Assert.Contains("/t/topic-10/10/1\"", first);
        Assert.DoesNotContain("fan_a", first);
        var body = "{\"user\":{\"username\":\"fan_a\",\"user_fields\":{\"1\":\"true\"}}}";
        var req = new HttpRequestMessage(HttpMethod.Post, "webhook") { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        req.Headers.Add("X-Discourse-Event", "user_updated");
        req.Headers.Add(WebhookSignature.Header, WebhookSignature.Sign("t", Encoding.UTF8.GetBytes(body)));
        Assert.Equal(HttpStatusCode.OK, (await http.SendAsync(req)).StatusCode);
        Assert.DoesNotContain("/t/topic-10/10/1\"", await Ask());
        await app.StopAsync(); await app.DisposeAsync();
    }

    // ---- Round 3: fail closed everywhere the field can't be read ----
    [Fact]
    public async Task Profile_with_user_fields_but_without_the_opt_out_field_is_treated_as_opted_out()
    {
        var f = FakeForum.Standard();
        f.FieldMissing.Add("fan_a");
        var (snap, stats) = await Client(f).FullSyncAsync(null);
        Assert.DoesNotContain(snap.LivePosts(), p => p.Username == "fan_a");
        Assert.Contains("fan_a", snap.OptedOut);
        Assert.True(stats.OptOutUnreadable > 0);
        Assert.Contains(snap.LivePosts(), p => p.Username == "fan_b");   // others with a readable, unticked field stay
    }

    [Fact]
    public async Task Known_member_whose_profile_read_fails_is_left_out_until_a_read_succeeds()
    {
        var f = FakeForum.Standard();
        var (first, _) = await Client(f).FullSyncAsync(null);
        Assert.Contains(first.LivePosts(), p => p.Username == "fan_a");
        f.Override = p => p.StartsWith("/u/fan_a") ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) : null;
        var (second, stats) = await Client(f).FullSyncAsync(first);
        Assert.DoesNotContain(second.LivePosts(), p => p.Username == "fan_a");
        Assert.True(stats.OptOutUnreadable > 0);
        f.Override = null;
        var (third, _) = await Client(f).FullSyncAsync(second);
        Assert.Contains(third.LivePosts(), p => p.Username == "fan_a");
    }

    [Fact]
    public async Task Webhook_without_the_field_never_opts_a_member_back_in()
    {
        var f = FakeForum.Standard();
        f.OptOutField["fan_a"] = "true";
        var (snap, _) = await Client(f).FullSyncAsync(null);
        foreach (var body in new[] { "{\"user\":{\"username\":\"fan_a\"}}", "{\"user\":{\"username\":\"fan_a\",\"user_fields\":{}}}", "{\"user\":{\"username\":\"fan_a\",\"user_fields\":{\"1\":\"false\"}}}" })
        {
            var o = WebhookEvents.Apply(snap, "user_updated", JsonDocument.Parse(body).RootElement, DateTimeOffset.UtcNow, optOutFieldId: 1);
            Assert.Contains("fan_a", o.Snapshot.OptedOut);              // still out: only a full sync can opt back in
            snap = o.Snapshot;
        }
    }

    [Fact]
    public async Task New_members_post_from_a_refetch_is_not_indexed_before_the_opt_out_check()
    {
        var f = FakeForum.Standard();
        var c = SyncTests.Client(f);
        var (snap, _) = await c.FullSyncAsync(null);
        var (posts, _) = await c.FetchTopicAsync(10, null);
        var newcomer = posts[0] with { PostId = 9901, PostNumber = 99, Username = "newcomer" };
        var fresh = posts.Append(newcomer).ToList();
        var empty = new OptOutCheck(new HashSet<string>(), new HashSet<string>());
        // Choice not read yet: held back.
        Assert.DoesNotContain(WebhookEvents.ReplaceTopic(snap, 10, fresh, DateTimeOffset.UtcNow, empty).Posts, p => p.Username == "newcomer");
        // Read as opted out (or unreadable): held back and remembered.
        var outNow = WebhookEvents.ReplaceTopic(snap, 10, fresh, DateTimeOffset.UtcNow, new OptOutCheck(new HashSet<string>(), new HashSet<string> { "newcomer" }));
        Assert.DoesNotContain(outNow.Posts, p => p.Username == "newcomer");
        Assert.Contains("newcomer", outNow.OptedOut);
        // Read and not opted out: indexed.
        Assert.Contains(WebhookEvents.ReplaceTopic(snap, 10, fresh, DateTimeOffset.UtcNow, new OptOutCheck(new HashSet<string> { "newcomer" }, new HashSet<string>())).Posts, p => p.Username == "newcomer");
        // Known members are unaffected.
        Assert.Contains(WebhookEvents.ReplaceTopic(snap, 10, fresh, DateTimeOffset.UtcNow, empty).Posts, p => p.Username == "fan_a");
    }

    [Fact]
    public void Answers_pause_when_the_last_successful_sync_is_too_old_and_resume_after_a_sync()
    {
        var t = DateTimeOffset.Parse("2026-11-29T03:00:00Z");
        var now = t;
        var snap = new ForumSnapshot
        {
            BaseUrl = "https://forum.test", SyncedAt = t,
            Posts = [new ForumPost { PostId = 1, TopicId = 10, PostNumber = 1, TopicTitle = "Rumble in the Jungle", TopicSlug = "rumble", CategoryId = 1, Username = "fan_a",
                UpdatedAt = t, Paragraphs = ["The Rumble in the Jungle was held in Kinshasa, Zaire, in October 1974."] }]
        };
        var holder = new IndexHolder(snap, null, TimeSpan.FromMinutes(60), () => now);
        const string q = "Where was the Rumble in the Jungle held?";
        Assert.Equal(AliArchive.Ask.Rag.Outcomes.Answered, holder.Ask(q).Outcome);
        now = t.AddMinutes(61);                      // syncs have been failing for over an hour
        Assert.True(holder.Stale);
        var paused = holder.Ask(q);
        Assert.Equal(AliArchive.Ask.Rag.Outcomes.FailClosed, paused.Outcome);
        Assert.Empty(paused.Citations);
        // The next successful sync purges the opted-out member and answers resume.
        holder.BeginSync();
        holder.CompleteSync(WebhookEvents.OptOut(snap with { SyncedAt = now }, "fan_a"));
        Assert.False(holder.Stale);
        Assert.DoesNotContain("fan_a", System.Text.Json.JsonSerializer.Serialize(holder.Ask(q)));
    }
}
