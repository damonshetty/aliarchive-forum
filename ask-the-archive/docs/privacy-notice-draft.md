# Draft privacy-notice addition (not applied)

Proposed new paragraph for the Privacy Policy (topic 16), under "How we use your information". It is a draft for the
owner to review. Wording in [brackets] needs the owner's decision.

> **Ask the Archive.** The forum has a search box called Ask the Archive. It answers questions by quoting public posts
> from the forum, and shows the username of the member who wrote each quoted post with a link to the topic, as the forum
> already does on every public post. It only uses posts that anyone can read without logging in. It never uses private
> messages, staff or private categories, or deleted, hidden or unlisted posts. If you delete or edit a post, or a
> moderator hides it, it is removed from Ask the Archive within [a few minutes] and no copy is kept after [30 days].
> The legal basis is our legitimate interest in helping visitors find information already published on the forum. You can
> ask us to leave your posts out of Ask the Archive by [contact method]. Questions typed into the box are not stored
> with your account; the server keeps only short-lived counts to limit abuse.

Diff against the live policy: one new paragraph; nothing else changes. Check before publishing:
- Confirm "not stored with your account" is true for the deployed nginx access logs (they hold IP addresses for the
  usual log retention period). Mention them or shorten their retention.
- An opt-out list needs a small code change (exclude usernames), and that isn't built yet. Either build it or remove that sentence.
