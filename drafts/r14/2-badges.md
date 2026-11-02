# Idea 2: badges (DRAFT, not created)

**Status:** draft only. No badges exist on the server.
All three are **manual-grant first**. Custom badge SQL needs the hidden `enable_badge_sql` setting, which runs SQL on the database, so it stays off unless Damon decides otherwise. The SQL below is for review only.

| Badge | Description (shown to members) | How it is earned | Icon (Font Awesome name) | Type |
|---|---|---|---|---|
| **Sourced Contributor** | Added a reliable source that staff accepted for a fact on the site. | Manual: a staff member grants it when they accept an "add a source" reply (see idea 4). Optional SQL: 3+ posts in fight threads containing an http link, each with at least 1 staff like. | `book` | Bronze |
| **Archive Donor** | Shared an item from their own collection, with permission, in Memorabilia & memories. | Manual only: granted when staff approve a topic with the rights tick and a credit line. SQL can't check rights. | `box-archive` | Silver |
| **Fight Historian** | Made sourced contributions to 10 or more different fight threads. | Manual, or the optional SQL below. | `landmark` | Gold |

Icons are generic glyphs. There's no use of Ali's name, image, signature or slogans.

## Optional SQL (review only; needs `enable_badge_sql`)
Fight Historian: 10+ distinct fight-category topics with a reply that contains a link and has a staff like.
```sql
SELECT p.user_id, MIN(p.created_at) granted_at
FROM posts p
JOIN topics t ON t.id = p.topic_id AND t.category_id = 5 AND t.deleted_at IS NULL
WHERE p.deleted_at IS NULL AND p.post_number > 1
  AND p.raw ~* 'https?://'
  AND EXISTS (SELECT 1 FROM post_actions pa JOIN users u ON u.id = pa.user_id
              WHERE pa.post_id = p.id AND pa.post_action_type_id = 2 AND (u.admin OR u.moderator))
GROUP BY p.user_id
HAVING COUNT(DISTINCT p.topic_id) >= 10
```
Sourced Contributor: the same query, with the last line changed to `HAVING COUNT(*) >= 3`. That means 3 qualifying posts in any fight threads.
Badge settings for both: Trigger "Update daily", Target posts off, Auto revoke on (a staff unlike removes the badge), Show on profile on.

## Review notes (pass 1, fixed)
- **Bug fixed:** the original `AND u.admin OR u.moderator` let any moderator's like on any post count. It's now in brackets.
- An http link doesn't prove a *good* source, which is why staff likes are required and manual grants come first.
- Icons: `box-archive` and `landmark` may need adding to the `svg_icons` site setting. That's a setting change, so it's not done.
- Category 5 is hard-coded as Fight Record & Stats (I checked by reading `/site.json`).
