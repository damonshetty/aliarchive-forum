using System.Threading.Channels;
using AliArchive.Ask.Forum;

namespace AliArchive.Ask.Api;

/// <summary>
/// Background re-sync. A full public sync every ASK_RESYNC_MINUTES (0 = off)
/// tombstones anything no longer public; topic re-fetches queued by webhooks
/// run in between. Both use the same anonymous, robots-aware, rate-limited client.
/// </summary>
public sealed class SyncWorker : BackgroundService
{
    private readonly IndexHolder _holder;
    private readonly AskSettings _settings;
    private readonly IHttpClientFactory _http;
    private readonly ILogger<SyncWorker> _log;
    private readonly Channel<int> _topics = Channel.CreateBounded<int>(new BoundedChannelOptions(500) { FullMode = BoundedChannelFullMode.DropOldest });

    public SyncWorker(IndexHolder holder, AskSettings settings, IHttpClientFactory http, ILogger<SyncWorker> log)
    {
        _holder = holder; _settings = settings; _http = http; _log = log;
    }

    public void QueueTopic(int topicId) => _topics.Writer.TryWrite(topicId);

    private DiscourseSync? _client;
    // One shared client, so the 1 s minimum gap holds across full syncs and topic re-fetches.
    private DiscourseSync Client() => _client ??= new(_http.CreateClient("forum"), new SyncOptions { BaseUrl = _settings.ForumBase, OptOutFieldId = _settings.OptOutFieldId, ApiKey = _settings.ForumApiKey, ApiUsername = _settings.ForumApiUsername });

    public async Task RefetchAsync(int topicId, CancellationToken ct)
    {
        var (posts, why) = await Client().FetchTopicAsync(topicId, null, ct);
        if (why.Contains("fetch-failed"))
            return; // forum error: leave the topic as it is (a removal already tombstoned it)
        OptOutCheck? check = null;
        if (_settings.OptOutFieldId is not null)
        {
            // New authors (choice never read): read their profiles first. Unreadable = opted out (fail closed).
            var snapshot = _holder.Snapshot;
            var unknown = posts.Select(p => p.Username.ToLowerInvariant()).Distinct().Where(n => n.Length > 0 && !snapshot.KnownMember(n)).ToList();
            var outNow = unknown.Count == 0 ? [] : await Client().OptedOutAsync(unknown, null, ct);
            check = new OptOutCheck(unknown.Where(n => !outNow.Contains(n)).ToHashSet(), unknown.Where(outNow.Contains).ToHashSet());
        }
        _holder.Update(s => WebhookEvents.ReplaceTopic(s, topicId, posts, DateTimeOffset.UtcNow, check));
    }

    public async Task FullSyncAsync(CancellationToken ct)
    {
        _holder.BeginSync();
        ForumSnapshot snap; SyncStats stats;
        try
        {
            (snap, stats) = await Client().FullSyncAsync(_holder.Snapshot, ct);
        }
        catch
        {
            _holder.AbortSync();
            throw;
        }
        if (stats.Reason is not null) _log.LogError("sync not run: {Reason}", stats.Reason);
        if (stats.OptOutUnreadable > 0) _log.LogWarning("sync: {Count} members' opt-out choice could not be read; their posts are left out until it can", stats.OptOutUnreadable);
        if (stats.KeepPrevious) _holder.AbortSync();
        else _holder.CompleteSync(snap);
        _log.LogInformation("sync: {Topics} topics, {Posts} posts, {New} new tombstones, {Req} requests", stats.Topics, stats.Posts, stats.NewTombstones, stats.Requests);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var next = _settings.ResyncMinutes > 0 ? DateTimeOffset.UtcNow : DateTimeOffset.MaxValue;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (DateTimeOffset.UtcNow >= next)
                {
                    await FullSyncAsync(stoppingToken);
                    next = DateTimeOffset.UtcNow.AddMinutes(_settings.ResyncMinutes);
                }
                using var tick = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                tick.CancelAfter(TimeSpan.FromSeconds(30));
                try
                {
                    var topic = await _topics.Reader.ReadAsync(tick.Token);
                    await RefetchAsync(topic, stoppingToken);
                }
                catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested) { }
            }
            catch (OperationCanceledException) { break; }
            catch (Exception e)
            {
                _log.LogWarning("sync error: {Type}", e.GetType().Name);
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken).ContinueWith(_ => { });
            }
        }
    }
}
