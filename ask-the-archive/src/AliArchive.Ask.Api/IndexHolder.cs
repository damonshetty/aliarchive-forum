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
