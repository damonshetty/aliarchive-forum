using System.Net;
using AliArchive.Ask.Api;
using AliArchive.Ask.Forum;
using AliArchive.Ask.Rag;

namespace AliArchive.Ask.Tests;

public class SyncTests
{
    internal static readonly List<TimeSpan> NoDelays = [];
    internal static DiscourseSync Client(FakeForum f, List<TimeSpan>? delays = null) =>
        new(new HttpClient(f), new SyncOptions { BaseUrl = "https://forum.test" },
            (t, _) => { (delays ?? []).Add(t); return Task.CompletedTask; });

    [Fact]
    public async Task Full_sync_indexes_only_public_regular_posts()
    {
        var f = FakeForum.Standard();
        var (snap, stats) = await Client(f).FullSyncAsync(null);
        Assert.Equal([100, 101, 110], snap.Posts.Select(p => p.PostId).Order());
        Assert.Equal(2, stats.Topics);
        Assert.Equal(1, stats.Excluded["whisper"]);
        Assert.Equal(1, stats.Excluded["hidden"]);
        Assert.Equal(1, stats.Excluded["deleted"]);
        Assert.Equal(1, stats.Excluded["non-regular-post"]);
        Assert.DoesNotContain(f.Requests, r => r.StartsWith("/t/20") || r.StartsWith("/t/30") || r.StartsWith("/t/40"));
    }

    [Theory]
    [InlineData(20, "non-public-category")]
    [InlineData(30, "private-message")]
    [InlineData(40, "unlisted")]
    public async Task Second_check_rejects_private_topics_even_if_the_forum_serves_them(int topicId, string reason)
    {
        var f = FakeForum.Standard();
        f.LeakPrivate = true;
        var c = Client(f);
        var (posts, why) = await c.FetchTopicAsync(topicId, await c.PublicCategoriesAsync());
        Assert.Empty(posts);
        Assert.Contains(reason, why);
    }

    [Fact]
    public async Task Resync_tombstones_deleted_posts_and_topics_moved_to_staff()
    {
        var f = FakeForum.Standard();
        var (first, _) = await Client(f).FullSyncAsync(null);
        f.Topics[0].Posts.RemoveAll(p => p.Id == 101);  // post deleted
        f.Topics[1].Category = 2;                        // topic moved to a staff category
        var (second, stats) = await Client(f).FullSyncAsync(first);
        Assert.Equal(2, stats.NewTombstones);
        Assert.Equal([100], second.LivePosts().Select(p => p.PostId));
        Assert.Contains(second.Tombstones, t => t.PostId == 101);
        var answer = new IndexHolder(second, null).Ask("rope-a-dope knockout eighth round");
        Assert.DoesNotContain(answer.Citations, c => c.Url.Contains("/10/2"));
    }

    [Fact]
    public async Task Restored_post_comes_back_and_its_tombstone_is_dropped()
    {
        var f = FakeForum.Standard();
        var (first, _) = await Client(f).FullSyncAsync(null);
        var removed = f.Topics[0].Posts.First(p => p.Id == 101);
        f.Topics[0].Posts.Remove(removed);
        var (second, _) = await Client(f).FullSyncAsync(first);
        f.Topics[0].Posts.Add(removed);
        var (third, _) = await Client(f).FullSyncAsync(second);
        Assert.Contains(third.LivePosts(), p => p.PostId == 101);
        Assert.DoesNotContain(third.Tombstones, t => t.PostId == 101);
    }

    [Fact]
    public async Task Forum_outage_keeps_the_previous_index()
    {
        var f = FakeForum.Standard();
        var (first, _) = await Client(f).FullSyncAsync(null);
        f.Override = p => p == "/site.json" ? new HttpResponseMessage(HttpStatusCode.BadGateway) : null;
        var (second, stats) = await Client(f).FullSyncAsync(first);
        Assert.True(stats.KeepPrevious);
        Assert.Same(first, second);
    }

    [Fact]
    public async Task One_topic_failing_with_5xx_keeps_that_topic()
    {
        var f = FakeForum.Standard();
        var (first, _) = await Client(f).FullSyncAsync(null);
        f.Override = p => p.StartsWith("/t/11") ? new HttpResponseMessage(HttpStatusCode.InternalServerError) : null;
        var (second, stats) = await Client(f).FullSyncAsync(first);
        Assert.Equal(0, stats.NewTombstones);
        Assert.Contains(second.LivePosts(), p => p.PostId == 110);
    }

    [Fact]
    public async Task Robots_disallow_stops_the_crawl()
    {
        var f = FakeForum.Standard();
        f.Robots = "User-agent: AliArchiveAskBot\nDisallow: /t/\n\nUser-agent: *\nAllow: /\n";
        var (_, stats) = await Client(f).FullSyncAsync(null);
        Assert.True(stats.RobotsBlocked);
        Assert.Equal(["/robots.txt"], f.Requests);
    }

    [Fact]
    public void Robots_matching_follows_longest_rule()
    {
        var r = RobotsTxt.Parse("User-agent: *\nDisallow: /t/\nAllow: /t/*.json$\n", "AnyBot");
        Assert.True(r.IsAllowed("/t/10.json"));
        Assert.False(r.IsAllowed("/t/10"));
        Assert.True(r.IsAllowed("/latest.json"));
    }

    [Fact]
    public async Task Honours_429_retry_after_and_spaces_requests()
    {
        var f = FakeForum.Standard();
        var hits = 0;
        f.Override = p =>
        {
            if (p != "/site.json" || hits++ > 0) return null;
            var r = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            r.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(7));
            return r;
        };
        var delays = new List<TimeSpan>();
        var (snap, _) = await Client(f, delays).FullSyncAsync(null);
        Assert.Contains(TimeSpan.FromSeconds(7), delays);
        Assert.NotEmpty(snap.Posts);
        // every request after the first waited for the 1 s minimum gap (clock is real, delay is fake)
        Assert.True(delays.Count(d => d > TimeSpan.Zero && d <= TimeSpan.FromSeconds(1)) >= f.Requests.Count - 2);
    }
}
