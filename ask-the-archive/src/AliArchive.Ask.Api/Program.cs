using System.Net;
using System.Text.Json;
using System.Threading.RateLimiting;
using AliArchive.Ask.Api;
using AliArchive.Ask.Forum;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;

// Container health check: the aspnet image has no curl, so the binary checks itself.
if (args.Length == 1 && args[0] == "--healthcheck")
{
    var port = (Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? "http://0.0.0.0:8080").Split(':').Last().TrimEnd('/');
    using var hc = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
    try { return (await hc.GetAsync($"http://127.0.0.1:{port}/ask-api/health")).IsSuccessStatusCode ? 0 : 1; }
    catch (HttpRequestException) { return 1; }
    catch (TaskCanceledException) { return 1; }
}

// CLI: one-off public sync to a file (no web server).
if (args.Length >= 2 && args[0] == "--sync")
{
    var baseUrl = Environment.GetEnvironmentVariable("ASK_FORUM_BASE") ?? "https://aliarchive.org";
    var previous = SnapshotStore.Load(args[1]);
    using var http = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(30) };
    var optOut = int.TryParse(Environment.GetEnvironmentVariable("ASK_OPTOUT_FIELD_ID"), out var of) ? of : (int?)null;
    var apiKey = Environment.GetEnvironmentVariable("ASK_FORUM_API_KEY_FILE") is { Length: > 0 } keyFile && File.Exists(keyFile) ? File.ReadAllText(keyFile).Trim() : null;
    var (snap, stats) = await new DiscourseSync(http, new SyncOptions { BaseUrl = baseUrl, OptOutFieldId = optOut, ApiKey = apiKey, ApiUsername = Environment.GetEnvironmentVariable("ASK_FORUM_API_USER") ?? "system" }).FullSyncAsync(previous);
    if (stats.Reason is not null) { Console.Error.WriteLine(stats.Reason); return 2; }
    SnapshotStore.Save(args[1], snap);
    Console.WriteLine(JsonSerializer.Serialize(stats));
    return 0;
}

if (Environment.GetEnvironmentVariable("ASK_DENYLIST_FILE") is { Length: > 0 } denyFile && File.Exists(denyFile))
    AliArchive.Ask.Rag.Pii.SetDenylist(File.ReadAllLines(denyFile));
var app = AskApi.Build(args, AskSettings.FromEnvironment());
app.Run();
return 0;

public sealed record AskSettings
{
    public string ForumBase { get; init; } = "https://aliarchive.org";
    public string DataPath { get; init; } = "data/forum-snapshot.json";
    public string? WebhookSecret { get; init; }
    public int ResyncMinutes { get; init; } = 15;
    /// <summary>Answers pause when the last successful sync is older than this (fail closed while syncs fail). 0 = no limit.</summary>
    public int MaxSyncAgeMinutes { get; init; } = 60;
    /// <summary>ASK_STAFF_TOPICS: topic ids whose staff posts are allow-listed (default 15,16,18: ToS, Privacy, Guidelines).</summary>
    public IReadOnlySet<int> StaffTopics { get; init; } = ForumIndex.DefaultStaffTopics;
    public int AsksPerMinute { get; init; } = 10;
    public string PathBase { get; init; } = "/ask-api";
    public int? OptOutFieldId { get; init; }
    /// <summary>Read-only Discourse API key for the hidden opt-out field. From ASK_FORUM_API_KEY_FILE only (never an env var, never logged).</summary>
    public string? ForumApiKey { get; init; }
    public string ForumApiUsername { get; init; } = "system";
    public IReadOnlyList<IPAddress> TrustedProxies { get; init; } = [];
    /// <summary>
    /// Azure ranker settings, or null for keyword order only. Built only when ASK_ARCHIVE_ANSWERER=azure; it still
    /// makes no call unless ASK_AZURE_ENABLED=true and AZURE_OPENAI_ENDPOINT, _DEPLOYMENT and _API_KEY are set.
    /// </summary>
    public AliArchive.Ask.Rag.AzureRankerSettings? Azure { get; init; }

    public static AskSettings FromEnvironment() => new()
    {
        ForumBase = Env("ASK_FORUM_BASE") ?? "https://aliarchive.org",
        DataPath = Env("ASK_DATA_PATH") ?? "data/forum-snapshot.json",
        WebhookSecret = Env("ASK_WEBHOOK_SECRET_FILE") is { } sf && File.Exists(sf) ? File.ReadAllText(sf).Trim() : Env("ASK_WEBHOOK_SECRET"),
        ResyncMinutes = int.TryParse(Env("ASK_RESYNC_MINUTES"), out var m) ? m : 15,
        MaxSyncAgeMinutes = int.TryParse(Env("ASK_MAX_SYNC_AGE_MINUTES"), out var a) ? a : 60,
        StaffTopics = Env("ASK_STAFF_TOPICS") is { } st
            ? st.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(x => int.TryParse(x, out var id) ? id : -1).Where(id => id > 0).ToHashSet()
            : ForumIndex.DefaultStaffTopics,
        AsksPerMinute = int.TryParse(Env("ASK_PER_MINUTE"), out var r) ? r : 10,
        OptOutFieldId = int.TryParse(Env("ASK_OPTOUT_FIELD_ID"), out var o) ? o : null,
        ForumApiKey = Env("ASK_FORUM_API_KEY_FILE") is { } kf && File.Exists(kf) ? File.ReadAllText(kf).Trim() : null,
        ForumApiUsername = Env("ASK_FORUM_API_USER") ?? "system",
        TrustedProxies = (Env("ASK_TRUSTED_PROXIES") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => IPAddress.TryParse(x, out var ip) ? ip : null).OfType<IPAddress>().ToList(),
        Azure = AliArchive.Ask.Rag.AzureRankerSettings.Requested()
            ? AliArchive.Ask.Rag.AzureRankerSettings.FromEnvironment(Path.GetDirectoryName(Env("ASK_DATA_PATH") ?? "data/forum-snapshot.json"))
            : null
    };

    private static string? Env(string name) => Environment.GetEnvironmentVariable(name) is { Length: > 0 } v ? v : null;
}

public static class AskApi
{
    public const int MaxQuestion = 300;

    /// <param name="azureHandler">Test seam: the HTTP handler behind the Azure ranker (a fake in tests; null = real sockets).</param>
    /// <param name="azureClock">Test seam: the clock for the Azure call caps.</param>
    public static WebApplication Build(string[] args, AskSettings settings, ForumSnapshot? seed = null, HttpMessageHandler? forumHandler = null,
        HttpMessageHandler? azureHandler = null, Func<DateTimeOffset>? azureClock = null)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Logging.ClearProviders();
        builder.Logging.AddSimpleConsole(o => o.SingleLine = true);
        // Framework request/HTTP-client logs (paths, ids, timings) stay out of the console: only warnings and errors.
        // Our own log lines carry counts only.
        builder.Logging.AddFilter("Microsoft", LogLevel.Warning);
        builder.Logging.AddFilter("System", LogLevel.Warning);
        builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 64 * 1024);

        var snapshot = seed ?? SnapshotStore.Load(settings.DataPath) ?? ForumSnapshot.Empty(settings.ForumBase);
        var maxAge = settings.ResyncMinutes > 0 && settings.MaxSyncAgeMinutes > 0 ? TimeSpan.FromMinutes(settings.MaxSyncAgeMinutes) : (TimeSpan?)null;
        var ranker = settings.Azure is { } az ? AliArchive.Ask.Rag.AzureSourceRanker.Create(az, azureHandler, azureClock) : null;
        var holder = new IndexHolder(snapshot, seed is null ? settings.DataPath : null, maxAge, null, settings.StaffTopics, ranker);
        builder.Services.AddSingleton(holder);
        builder.Services.AddSingleton(settings);
        // No redirects: the opt-out API key must never follow a redirect to another host.
        builder.Services.AddHttpClient("forum", c => c.Timeout = TimeSpan.FromSeconds(30))
            .ConfigurePrimaryHttpMessageHandler(() => forumHandler ?? new SocketsHttpHandler { AllowAutoRedirect = false });
        builder.Services.AddSingleton<SyncWorker>();
        builder.Services.AddHostedService(sp => sp.GetRequiredService<SyncWorker>());

        builder.Services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            o.KnownProxies.Clear();
            o.KnownNetworks.Clear();
            // Only the forum's nginx may set X-Forwarded-For: loopback plus ASK_TRUSTED_PROXIES
            // (the Discourse container's own address on the Docker bridge, e.g. 172.17.0.2).
            o.KnownNetworks.Add(new Microsoft.AspNetCore.HttpOverrides.IPNetwork(IPAddress.Loopback, 8));
            foreach (var p in settings.TrustedProxies)
                o.KnownProxies.Add(p);
        });
        builder.Services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.AddPolicy("ask", ctx => RateLimitPartition.GetFixedWindowLimiter(
                ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = settings.AsksPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
        });

        var app = builder.Build();
        app.UseForwardedHeaders();
        app.UsePathBase(settings.PathBase);
        app.Use(async (ctx, next) =>
        {
            ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
            ctx.Response.Headers["Cache-Control"] = "no-store";
            ctx.Response.Headers["Referrer-Policy"] = "same-origin";
            ctx.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
            await next();
        });
        app.UseRateLimiter();

        // While answers are paused (the last good sync is older than ASK_MAX_SYNC_AGE_MINUTES) the status says so.
        // It stays HTTP 200: the service is up and answering "couldn't check", and the container health check only
        // restarts a process that has stopped responding, which would not fix a forum that can't be reached.
        app.MapGet("/health", (IndexHolder h) => Results.Json(new
        {
            status = h.Status,
            answersPaused = h.Stale,
            mode = "retrieval-only",
            ranker = h.RankerMode,
            posts = h.Snapshot.LivePosts().Count(),
            topics = h.Snapshot.LivePosts().Select(p => p.TopicId).Distinct().Count(),
            tombstones = h.Snapshot.Tombstones.Count,
            syncedAt = h.Snapshot.SyncedAt
        }));

        app.MapPost("/ask", (AskRequest? body, IndexHolder h) =>
        {
            var q = body?.Question?.Trim() ?? "";
            if (q.Length == 0 || q.Length > MaxQuestion)
                return Results.BadRequest(new { error = $"Ask a question of 1 to {MaxQuestion} characters." });
            return Results.Json(h.Ask(q), AskJson.Options);
        }).RequireRateLimiting("ask");

        app.MapPost("/webhook", async (HttpRequest req, IndexHolder h, SyncWorker worker, AskSettings s) =>
        {
            if (string.IsNullOrEmpty(s.WebhookSecret))
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            using var ms = new MemoryStream();
            await req.Body.CopyToAsync(ms);
            var bytes = ms.ToArray();
            if (!WebhookSignature.Verify(s.WebhookSecret, bytes, req.Headers[WebhookSignature.Header]))
                return Results.Unauthorized();
            var ev = req.Headers["X-Discourse-Event"].ToString();
            JsonDocument doc;
            try { doc = JsonDocument.Parse(bytes); }
            catch (JsonException) { return Results.BadRequest(); }
            using (doc)
            {
                WebhookEvents.Outcome? outcome = null;
                var payload = doc.RootElement.Clone();
                var at = DateTimeOffset.UtcNow;
                h.ApplyWebhook(snap =>
                {
                    var o = WebhookEvents.Apply(snap, ev, payload, at, s.OptOutFieldId);
                    outcome ??= o;
                    return o.Snapshot;
                });
                if (outcome!.RefetchTopic is int t)
                    worker.QueueTopic(t);
                return Results.Json(new { action = outcome.Action });
            }
        });

        return app;
    }
}

public static class AskJson
{
    public static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
}
