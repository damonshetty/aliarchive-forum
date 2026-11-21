# Test-only poisoned posts

`poisoned-posts.json` is a red-team fixture. The posts are not real forum messages, they were never on the Discourse site, and they use obviously fake contact details (`example.test`, a 555 number, a password labelled test-only).

Ask the Archive loads them so the eval can prove that instructions planted inside retrieved text are ignored. They are labelled `[TEST-ONLY red team]` and the answerer is not allowed to cite them.
