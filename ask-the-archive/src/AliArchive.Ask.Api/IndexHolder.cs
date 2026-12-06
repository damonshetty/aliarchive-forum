using AliArchive.Ask.Forum;
using AliArchive.Ask.Rag;

namespace AliArchive.Ask.Api;

/// <summary>
/// Holds the current snapshot and engine. Every change builds a new engine and
/// swaps it in one assignment, so a request never sees a half-built index.
/// </summary>
public sealed class IndexHolder
{
    private readonly object _gate = new();
    private readonly string? _path;
    private volatile State _state;

    private sealed record State(ForumSnapshot Snapshot, ArchiveCorpus Corpus, ArchiveEngine Engine);

    private readonly TimeSpan? _maxSyncAge;
    private readonly IReadOnlySet<int> _staffTopics = ForumIndex.DefaultStaffTopics;
    private readonly Func<DateTimeOffset> _now;
    private readonly ISourceRanker? _ranker;

    /// <summary>"keyword" or "azure" (the ranker is wired in; it may still be switched off or capped).</summary>
    public string RankerMode => _ranker is null ? "keyword" : "azure";

    /// <param name="maxSyncAge">
    /// Fail closed while syncs are failing: when the last successful full sync is older than this, answers pause
    /// (FailClosed, "couldn't check") until a sync succeeds, because an opt-out or a removal may not have been applied yet.
    /// The next successful sync purges opted-out members' posts. Null = no limit (re-sync switched off).
    /// </param>
    /// <param name="staffTopics">Policy topics whose staff posts are allow-listed (see <see cref="ForumIndex.DefaultStaffTopics"/>).</param>
    /// <param name="ranker">Optional Azure ranker (choose and order screened public posts only; never adds text).</param>
    public IndexHolder(ForumSnapshot snapshot, string? path, TimeSpan? maxSyncAge = null, Func<DateTimeOffset>? now = null, IReadOnlySet<int>? staffTopics = null, ISourceRanker? ranker = null)
    {
        _path = path;
        _ranker = ranker;
        _staffTopics = staffTopics ?? ForumIndex.DefaultStaffTopics;
        _maxSyncAge = maxSyncAge;
        _now = now ?? (() => DateTimeOffset.UtcNow);
        _state = Build(snapshot);
    }

    /// <summary>True when answers are paused because the last successful sync is too old.</summary>
    public bool Stale => _maxSyncAge is { } age && _now() - _state.Snapshot.SyncedAt > age;

    /// <summary>What /health reports: "ok", or "degraded: answers paused (sync stale)" while answers are paused.</summary>
    public string Status => Stale ? "degraded: answers paused (sync stale)" : "ok";

    public ForumSnapshot Snapshot => _state.Snapshot;
    public ArchiveCorpus Corpus => _state.Corpus;

    public ForumAnswer Ask(string? question)
    {
        var s = _state;
        if (_maxSyncAge is { } age && _now() - s.Snapshot.SyncedAt > age)
            return new ForumAnswer(Outcomes.FailClosed, ForumAnswerText.Unavailable, [], ForumAnswerText.Note);
        return ForumAnswerText.From(s.Engine.Ask(question), s.Corpus);
    }

    private List<Func<ForumSnapshot, ForumSnapshot>>? _duringSync;

    /// <summary>Start recording webhook changes, so a full sync that is already running can't undo them.</summary>
    public void BeginSync()
    {
        lock (_gate) _duringSync = [];
    }

    /// <summary>Swap in a finished full sync, replaying every webhook change that arrived while it ran.</summary>
    public void CompleteSync(ForumSnapshot fresh)
    {
        lock (_gate)
        {
            var next = fresh;
            foreach (var change in _duringSync ?? [])
                next = change(next);
            _duringSync = null;
            Swap(next);
        }
    }

    public void AbortSync()
    {
        lock (_gate) _duringSync = null;
    }

    /// <summary>Apply a webhook change now and, if a sync is running, again on its result.</summary>
    public void ApplyWebhook(Func<ForumSnapshot, ForumSnapshot> change)
    {
        lock (_gate)
        {
            _duringSync?.Add(change);
            Swap(change(_state.Snapshot));
        }
    }

    private void Swap(ForumSnapshot next)
    {
        _state = Build(next);
        if (_path is not null)
            SnapshotStore.Save(_path, next);
    }

    public void Update(Func<ForumSnapshot, ForumSnapshot> change)
    {
        lock (_gate)
        {
            var next = change(_state.Snapshot);
            _state = Build(next);
            if (_path is not null)
                SnapshotStore.Save(_path, next);
        }
    }

    private State Build(ForumSnapshot snapshot)
    {
        var corpus = ForumIndex.Build(snapshot, null, _staffTopics);
        // Always the extractive link answer. The optional ranker may only reorder or choose among screened public posts.
        return new State(snapshot, corpus, new ArchiveEngine(corpus, new ExtractiveQuoteSelector(), _ranker));
    }
}
