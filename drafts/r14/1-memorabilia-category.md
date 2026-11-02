# Idea 1: "Memorabilia & memories" category (DRAFT, not applied)

**Status:** draft only. Nothing has been changed on the server.

## Read-only finding that shapes this draft
The site already has **Memorabilia** (category 9) and **Stories & Memories** (category 6). A third, overlapping category would split posts and confuse members.
**Recommendation:** don't create a new category. Rename and upgrade category 9 to "Memorabilia & memories", and leave category 6 for stories without objects.

## Proposed name, slug and description
- Name: **Memorabilia & memories**
- Slug: keep `memorabilia`, so existing links still work.
- Description (under 300 characters):
  > Share Ali memorabilia you own: programmes, tickets, posters, photos and other items, plus the memory behind each one. Every item needs a what, when, where and source. Only post photos you took yourself or have permission to share. Fan site; uploads are checked by staff before they appear.

## Topic template (the category's "topic template" setting)
```
**What is it?**
(e.g. "Fight programme, Ali vs Frazier I, 1971")

**When?**
(date of the item or event, as exact as you know it)

**Where?**
(venue, city or country it comes from)

**Source / how you know**
(e.g. printed date on the item, ticket stub, a link to a reliable reference. Say "unknown" if you don't know.)

**Your memory or story**
(optional: how you got it, what it means to you)

**Credit line**
from the collection of @your-username

- [ ] I took these photos myself, or I have permission to share them, and I own the item or have the owner's permission to post it.
```
*Note:* Discourse can't force anyone to tick a box in a template. The tick is a prompt, not a lock. The real safeguard is staff approval (below).

## Planned settings (to apply only after Damon approves; not applied)
| Setting | Planned value | Why |
|---|---|---|
| Category: require topic approval | ON | Staff check rights before anything goes public |
| Category: require reply approval | ON (first 3 months) | Replies can carry photos too |
| Category: topic template | text above | Gets the facts and the rights tick from the start |
| Category: minimum trust level to create a topic | TL1 | Cuts spam |
| Site: `authorized_extensions` | jpg, jpeg, png, webp only | No documents or executables. **Site-wide**, so check that other categories don't need other file types |
| Site: `max_image_size_kb` | 4096 | Keeps the [ALI HOST TBC] storage use down |
| Site: `strip_image_metadata` | ON | Removes members' GPS and EXIF data |
| Approval-only sign-up | unchanged (stays ON) | Round rule |

## Photo rules
[ALI PHOTO RULES TBC]

## Hosting
Uploaded images would be stored on [ALI HOST TBC]. Take the storage and backup size into account before switching this on.

## Review notes (pass 1, fixed)
- I removed the word "Official" from the template example because it could suggest a link to Ali's brand owners.
- I flagged `authorized_extensions` as site-wide, not per category.
- I said plainly that the tick box can't be enforced and staff approval is the real check.
