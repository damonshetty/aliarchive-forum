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

    public IndexHolder(ForumSnapshot snapshot, string? path)
    {
        _path = path;
        _state = Build(snapshot);
    }

    public ForumSnapshot Snapshot => _state.Snapshot;
    public ArchiveCorpus Corpus => _state.Corpus;

    public ForumAnswer Ask(string? question)
    {
        var s = _state;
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

    private static State Build(ForumSnapshot snapshot)
    {
        var corpus = ForumIndex.Build(snapshot);
        // Always the extractive, retrieval-only answerer. No model is wired in.
        return new State(snapshot, corpus, new ArchiveEngine(corpus, new ExtractiveQuoteSelector()));
    }
}
