using System.Text;
using System.Text.Json;
using AliArchive.Ask.Forum;

namespace AliArchive.Ask.Tests;

public class WebhookTests
{
    [Fact]
    public void Signature_accepts_only_the_right_secret_and_body()
    {
        var body = Encoding.UTF8.GetBytes("{\"post\":{\"id\":1}}");
        var sig = WebhookSignature.Sign("s3cret-test", body);
        Assert.StartsWith("sha256=", sig);
        Assert.True(WebhookSignature.Verify("s3cret-test", body, sig));
        Assert.False(WebhookSignature.Verify("other", body, sig));
        Assert.False(WebhookSignature.Verify("s3cret-test", Encoding.UTF8.GetBytes("{\"post\":{\"id\":2}}"), sig));
        Assert.False(WebhookSignature.Verify("s3cret-test", body, null));
        Assert.False(WebhookSignature.Verify("s3cret-test", body, sig[7..]));
        Assert.False(WebhookSignature.Verify(null, body, sig));
    }

    private static async Task<ForumSnapshot> Synced() => (await SyncTests.Client(FakeForum.Standard()).FullSyncAsync(null)).Snapshot;

    [Theory]
    [InlineData("post_destroyed", "{\"post\":{\"id\":101,\"topic_id\":10}}")]
    [InlineData("post_edited", "{\"post\":{\"id\":101,\"topic_id\":10,\"hidden\":true}}")]
    [InlineData("post_edited", "{\"post\":{\"id\":101,\"topic_id\":10,\"deleted_at\":\"2026-11-28T00:00:00Z\"}}")]
    [InlineData("post_edited", "{\"post\":{\"id\":101,\"topic_id\":10,\"post_type\":4}}")]
    public async Task Post_removals_take_effect_immediately(string ev, string json)
    {
        var snap = await Synced();
        var o = WebhookEvents.Apply(snap, ev, JsonDocument.Parse(json).RootElement, DateTimeOffset.UtcNow);
        Assert.Equal("tombstoned-post", o.Action);
        Assert.DoesNotContain(o.Snapshot.LivePosts(), p => p.PostId == 101);
        Assert.Null(o.RefetchTopic);
    }

    [Theory]
    [InlineData("topic_destroyed", "{\"topic\":{\"id\":10}}", "tombstoned-topic")]
    [InlineData("topic_edited", "{\"topic\":{\"id\":10,\"visible\":false}}", "tombstoned-topic")]
    [InlineData("topic_edited", "{\"topic\":{\"id\":10,\"archetype\":\"private_message\"}}", "tombstoned-topic")]
    [InlineData("topic_edited", "{\"topic\":{\"id\":10}}", "tombstoned-topic-pending-recheck")]
    public async Task Topic_events_remove_the_whole_topic_first(string ev, string json, string action)
    {
        var snap = await Synced();
        var o = WebhookEvents.Apply(snap, ev, JsonDocument.Parse(json).RootElement, DateTimeOffset.UtcNow);
        Assert.Equal(action, o.Action);
        Assert.DoesNotContain(o.Snapshot.LivePosts(), p => p.TopicId == 10);
    }

    [Fact]
    public async Task New_or_edited_posts_only_queue_a_public_refetch()
    {
        var snap = await Synced();
        var o = WebhookEvents.Apply(snap, "post_created", JsonDocument.Parse("{\"post\":{\"id\":999,\"topic_id\":11,\"cooked\":\"<p>injected</p>\"}}").RootElement, DateTimeOffset.UtcNow);
        Assert.Equal(11, o.RefetchTopic);
        Assert.Same(snap, o.Snapshot); // webhook bodies never add content directly
    }

    [Fact]
    public async Task Refetch_after_pending_recheck_restores_a_still_public_topic()
    {
        var f = FakeForum.Standard();
        var c = SyncTests.Client(f);
        var (snap, _) = await c.FullSyncAsync(null);
        var o = WebhookEvents.Apply(snap, "topic_edited", JsonDocument.Parse("{\"topic\":{\"id\":10}}").RootElement, DateTimeOffset.UtcNow);
        var (posts, _) = await c.FetchTopicAsync(10, null);
        var back = WebhookEvents.ReplaceTopic(o.Snapshot, 10, posts, DateTimeOffset.UtcNow);
        Assert.Equal(2, back.LivePosts().Count(p => p.TopicId == 10));
    }
}
