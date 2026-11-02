# Round 14: Venue Growth ideas, drafts only

Source: /workspace/supply-growth/Ali-Archive/builder-ideas.md (read only). **Nothing has been applied on the Discourse server**: no categories, badges, settings, tags or posts. Every server check was a read-only anonymous API call. No email or messages were sent. Placeholders still to fill in: [ALI HOST TBC], [ALI PHOTO RULES TBC].

| # | File | Status | Decision needed |
|---|------|--------|-----------------|
| 1 | [1-memorabilia-category.md](1-memorabilia-category.md) | Draft ready. Upgrades existing category 9 rather than creating a duplicate | Rename category 9? Approve the approval and upload settings (the upload limit is site-wide) |
| 2 | [2-badges.md](2-badges.md) | Draft ready. Manual grants, with optional SQL (operator bug fixed) | Manual only, or turn on `enable_badge_sql`? |
| 3 | [3-donor-credit.md](3-donor-credit.md) | Draft ready. Text convention, no plugin needed | Approve the format |
| 4 | [4-add-a-source.md](4-add-a-source.md) | Draft ready. 19 fight threads found with no fact source | Bulk-add the Wikipedia source first, or tag and prompt members? |
| 5 | [5-contributor-welcome.md](5-contributor-welcome.md) | Text ready. Not sent or scheduled | Where to use it (`welcome_user` or a staff PM) |

Checks: `python3 tools/brand_lint.py --files drafts/r14/*.md` gives 0 hits. A manual scan found no wording that suggests a link to MAE, ABG or the Ali family or estate. Each file ends with its review notes from one critical review pass.
