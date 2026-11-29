# Idea 2: badges (DRAFT v2, not created)

**Status:** draft only. All three start as **manual grants**. The optional SQL needs the hidden `enable_badge_sql` setting, which stays off unless the owner decides otherwise.

| Badge | Description (shown to members) | How it is earned | Icon (default set) | Type |
|---|---|---|---|---|
| **Sourced Contributor** | Added a reliable source that staff accepted for a fact on the site. | Manual: granted when staff accept a source (see idea 4 and the monthly thread C). Optional SQL below. | `book` | Bronze |
| **Archive Donor** | Shared an item from their own collection, with permission, in Memorabilia & memories, as photos or as a text description (idea B). | Manual only. SQL can't check rights. | `gift` | Silver |
| **Fight Historian** | Accepted sources on 10 or more different fight threads. | Manual, or the optional SQL. | `trophy` | Gold |

The icons are generic glyphs from Discourse's default set, so no `svg_icons` change is needed. There's no use of Ali's name, image, signature or slogans.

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
Sourced Contributor: the same query with `HAVING COUNT(*) >= 3`.
Settings for both: Trigger "Update daily", Auto revoke on, Show on profile on.

## Review notes
- v1: fixed the `AND u.admin OR u.moderator` precedence bug.
- v2: icons changed to `book`, `gift` and `trophy` (default set, no setting change). Archive Donor now also covers text-only donations (idea B).
- v2 critical pass: a link alone doesn't prove a good source, so staff likes and manual grants stay the gate. Category 5 is hard-coded (I checked it in `/site.json`).
