# Round 14: Venue Growth ideas, drafts only (v2)

Sources: /workspace/supply-growth/Ali-Archive/builder-ideas.md, and Venue Growth's round 1 review in /workspace/supply-growth/iteration-log.md (both read only). **Nothing has been applied on the Discourse server.** The only server contact was read-only, logged-out page reads. No email or messages were sent. Placeholders still to fill in: [ALI HOST TBC], [ALI PHOTO RULES TBC], [REVIEW TIME TBC].

**Counts:** 61 pro fights. 36 fight threads covering 39 of those fights (3 threads cover two fights each). 22 fights have no thread of their own but are in the full record and the explorer. Of the 36 threads, 19 have no fact source. Category 5 has 44 topics in total (36 fight threads + 8 hubs).

| # | File | Status | Decision needed |
|---|------|--------|-----------------|
| 1 | [1-memorabilia-category.md](1-memorabilia-category.md) | v2. Upgrades category 9. Copyright tick, signed (not verified), title bans, disclaimer in the 278-character description, holds only for image replies and new members | Rename category 9? Approve the site-wide holds? |
| 2 | [2-badges.md](2-badges.md) | v2. Manual first. Icons `book`, `gift`, `trophy` (no setting change) | Manual only, or `enable_badge_sql`? |
| 3 | [3-donor-credit.md](3-donor-credit.md) | v2. Photo Archive only with the donor's yes. Credit-change route added | Approve the format |
| 4 | [4-add-a-source.md](4-add-a-source.md) | v2. Counts reconciled. Tag `extra-sources-wanted`. The prompt is an invitation | **Bulk-add the Wikipedia source to the 19 live threads?** |
| 5 | [5-contributor-welcome.md](5-contributor-welcome.md) | v2. Copyright, quoting, signed items, removals, review time and Photo Archive rules. Text only | Where to use it |
| A | [A-rights-and-removals.md](A-rights-and-removals.md) | New. Legal page that points to /t/19 | Approve. Wording matches /t/19. legal@ address must work at launch (in launch-checklist.md) |
| B | [B-describe-dont-photograph.md](B-describe-dont-photograph.md) | New. Text, back, label or link route. Counts for Archive Donor | Approve |
| C | [C-monthly-source-a-fight.md](C-monthly-source-a-fight.md) | New. 3 threads a month, by hand, no prizes | Approve (depends on idea 4 step 1) |

Checks: `python3 tools/brand_lint.py --files drafts/r14/*.md` gives 0 hits. A manual scan for "official", "endorsed", "partner" and "licensed" found them only in disclaimers and bans. Each file ends with its review notes (v1, v2 and the critical pass).
