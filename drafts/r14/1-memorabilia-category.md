# Idea 1: "Memorabilia & memories" category (DRAFT v2, not applied)

**Status:** draft only. Nothing has been changed on the server.

## Read-only finding that shapes this draft
The site already has **Memorabilia** (category 9) and **Stories & Memories** (category 6).
**Recommendation:** don't create a new category. Rename and upgrade category 9 to "Memorabilia & memories", keep the slug `memorabilia` so existing links work, and leave category 6 for stories without objects.

## Category description (278 of 300 characters)
> Share Ali memorabilia you own: programmes, tickets, posters and more, plus the memory behind each item. Give what, when, where and source. We can't value or authenticate items. Unofficial fan archive, not connected to Ali's family, estate or brand owners. Staff check new posts.

## Topic template
```
**What is it?**
(e.g. "Fight programme, Ali vs Frazier I, 1971")

**When?**
(date of the item or event, as exact as you know it)

**Where?**
(venue, city or country it comes from)

**Source / how you know**
(e.g. printed date on the item, ticket stub, a link to a reliable reference. Say "unknown" if you don't know.)

**Signed?**
(If yes, write "signed (not verified)". We can't value or authenticate items, so please don't claim an item is genuine.)

**Your memory or story**
(optional)

**Credit line**
from the collection of @your-username

**OK to also show this in the Photo Archive?** yes / no

- [ ] I own this item (or have the owner's permission), and I took these photos myself (or have permission to share them).
- [ ] I understand that owning a print, poster or programme doesn't mean I own the copyright in the photo or artwork on it. For those, I've checked [ALI PHOTO RULES TBC] before posting. (No suitable photo? See "describe it, don't photograph it": B-describe-dont-photograph.md.)

Want your own post removed or your credit changed? Flag the post or message @staff and we'll do it. Think something here uses your rights without permission? Flag it or follow our Copyright & Takedown Policy (/t/19). We remove content when a notice looks valid.
```
*Note:* Discourse can't force anyone to tick a box in a template. The ticks are prompts. Staff approval is the real check.

## Title rules (staff enforce these on approval; optional `watched_words` "require approval" entries need a separate approval)
- No "COA", "authenticated", "authentic", "certified", "genuine" or "official" in titles.
- Signed items: "signed (not verified)".

## Planned settings (to apply only after the owner approves; not applied)
| Setting | Planned value | Why |
|---|---|---|
| Category: require topic approval | ON | Staff check rights before an item goes public |
| Category: require reply approval | **OFF** | Holding every reply adds friction. Use the two site-wide holds below instead |
| Site: `skip_review_media_groups` | `admins|moderators|trust_level_1` (now `admins|moderators|trust_level_0`, so nothing is held) | Holds posts **with images** from **new members (TL0)** only. The setting exists on this version (checked read-only, 2 Nov). Site-wide |
| Site: `approve_unless_allowed_groups` | `admins|moderators|trust_level_1` (now `admins|moderators|trust_level_0`, so nothing is held) | Holds all posts from **new members (TL0)** only. Site-wide. `approve_post_count` stays 0 |
| Category: topic template | text above | Gets the facts, rights ticks and Photo Archive choice from the start |
| Category: minimum trust level to create a topic | TL1 | Cuts spam |
| Site: `authorized_extensions` | jpg, jpeg, png, webp | **Site-wide**, so check that other categories don't need other file types |
| Site: `max_image_size_kb` | 4096 | Keeps [ALI HOST TBC] storage use down |
| Site: `strip_image_metadata` | ON | Removes members' GPS and EXIF data |
| Approval-only sign-up | unchanged (ON) | Round rule |

**What contributors see after posting:** "Thanks! Staff will review your post within [REVIEW TIME TBC]. You'll get a notification when it's approved, or a message if we need anything."
(This goes in the guide and the template intro. Discourse's own "awaiting approval" notice still shows as well.)

## Photo rules
[ALI PHOTO RULES TBC]

## Hosting
Uploaded images would be stored on [ALI HOST TBC].

## Review notes
- v1: removed "Official" from the example, flagged the site-wide upload setting, and noted that ticks can't be enforced.
- v2: added the copyright-vs-ownership tick, signed (not verified), the title bans, the disclaimer in the description, the removals line, the Photo Archive yes/no and the notification line. Reply approval is replaced by holds for images and new members.
- v2 critical pass: the image and new-member holds are **site-wide**, not category-only, so they affect every category. That's acceptable before launch but the owner should know. Banned title words are a staff checklist item, because watched words would be another setting change.
- v3: the removals line now matches /t/19 ("remove when a notice looks valid"). Donors can still remove their own posts on request. The holds are now **TL0 only**. On this Discourse version they're the group settings `approve_unless_allowed_groups` and `skip_review_media_groups`. The old `*_trust_level` names don't exist, so I corrected them. I kept the image hold because the setting exists. It's redundant while all TL0 posts are held anyway, but it still applies if the general hold is ever relaxed.
