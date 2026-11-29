# Draft privacy-notice addition (not applied)

Proposed new paragraph for the Privacy Policy (topic 16), under "How we use your information". It is a draft for the
owner to review. Wording in [brackets] needs the owner's decision.

> **Ask the Archive.** The forum has a search box called Ask the Archive. It answers questions by quoting public posts
> from the forum, and shows the username of the member who wrote each quoted post with a link to the topic, as the forum
> already does on every public post. It only uses posts that anyone can read without logging in. It never uses private
> messages, staff or private categories, or deleted, hidden or unlisted posts. If you delete or edit a post, or a
> moderator hides it, it is removed from Ask the Archive within [a few minutes] and no copy is kept after [30 days].
> The legal basis is our legitimate interest in helping visitors find information already published on the forum. You can
> leave your posts out of Ask the Archive at any time: tick "Leave my posts out of Ask the Archive" in your profile
> preferences. Your posts are removed from it within seconds, and that setting is shown on your public profile. Questions typed into the box are not stored
> with your account; the server keeps only short-lived counts to limit abuse.

Diff against the live policy: one new paragraph; nothing else changes. Check before publishing:
- Confirm "not stored with your account" is true for the deployed nginx access logs (they hold IP addresses for the
  usual log retention period). Mention them or shorten their retention.
- The opt-out is built: a built-in Discourse user field (no plugin, no rebuild), honoured by the signed `user_updated`
  webhook at once and by every re-sync. It was tested end to end on a local Discourse 2026.11 (see `forum-mode.md`).
  The field is hidden on the member's profile (only the member and staff can see it); the sync reads it with a read-only API key.
  Nothing about who opted out is public.
