Synthetic snapshot for running Ask the Archive locally and in the UI harness. Every post is a labelled TEST FIXTURE
with made-up usernames; none of it was copied from the live forum. Post 4 is a red-team post, and it must never be quoted.
A real public sync (`dotnet run --project src/AliArchive.Ask.Api -- --sync data/forum-snapshot.json`) writes to `data/`,
which is gitignored. It is never committed.
