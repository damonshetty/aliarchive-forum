# 320 px check: profile, preferences and admin pages

Throwaway empty local Discourse (2026.11.0-latest.1, same commit as live) with this branch's theme and footer installed, signed in as a local-only admin. `local-check-320.mjs`, run 28 Nov 2026. The same pages in Discourse safe mode (`?safe_mode=no_themes`) are the core baseline.

| Page (320 px, signed in) | Page width (px) | axe with this theme | axe in safe mode (no themes) | New with theme |
|---|---:|---|---|---|
| profile | 320 (core 320) | link-name(serious) | link-name(serious) | none |
| activity | 320 (core 320) | link-in-text-block(serious), link-name(serious) | link-in-text-block(serious), link-name(serious) | none |
| prefs-account | 320 (core 320) | button-name(critical), label(critical), link-name(serious) | button-name(critical), label(critical), link-name(serious) | none |
| prefs-profile | 320 (core 320) | link-name(serious) | link-name(serious) | none |
| prefs-interface | 320 (core 320) | link-name(serious) | link-name(serious) | none |
| prefs-notifications | 320 (core 320) | link-name(serious) | link-name(serious) | none |
| admin-dashboard | 485 (core 485) | aria-command-name(serious), link-in-text-block(serious) | aria-command-name(serious), link-in-text-block(serious) | none |
| admin-users | 320 (core 320) | aria-required-children(critical), link-in-text-block(serious), link-name(serious) | aria-required-children(critical), link-in-text-block(serious), link-name(serious) | none |
| admin-themes | 320 (core 320) | button-name(critical), link-in-text-block(serious) | button-name(critical), link-in-text-block(serious) | none |

**Found and fixed in this PR:** on phones the user profile/preferences nav is icon-only, and the active tab's icon kept core's gold colour, so it vanished on the theme's gold active tab (`prefs-account-before-fix@m320.jpg`). The Round 18 block now gives active-pill icons the ink colour (`prefs-account@m320.jpg`). axe does not catch this (it is an SVG icon, not text).

**Result:** the theme adds no axe violation and no horizontal scroll on any of these pages. Every violation listed is also there with themes off (Discourse core). The admin dashboard is 485 px wide at 320 px in both runs (core `db-site-advice` banner); admin pages are staff-only, so this goes to the upstream draft, not this PR.
