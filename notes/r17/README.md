# r17 (15 Nov 2026, Europe/London)

Preview-only changes after backup `ali-archive-2026-11-15-011933-v2026-10-0-latest-1-20261020161054.tar.gz` (SHA-256 `b1ac3d6ce122ca095f72f0744449ab6f8244b1f1158663471bf2e02310327903`).

## Fight write-ups

Unique prose added above the existing stats block on five Improve-first threads. Word counts are of the new "The story" section only (markdown links counted as their visible text):

| Topic | Words | Wikipedia article used |
| --- | ---: | --- |
| [/t/34](https://<server-ip-dashed>.sslip.io/t/34) | 298 | [The Rumble in the Jungle](https://en.wikipedia.org/wiki/The_Rumble_in_the_Jungle) |
| [/t/35](https://<server-ip-dashed>.sslip.io/t/35) | 287 | [Thrilla in Manila](https://en.wikipedia.org/wiki/Thrilla_in_Manila) |
| [/t/31](https://<server-ip-dashed>.sslip.io/t/31) | 266 | [Fight of the Century](https://en.wikipedia.org/wiki/Fight_of_the_Century) |
| [/t/25](https://<server-ip-dashed>.sslip.io/t/25) | 294 | [Sonny Liston vs. Cassius Clay](https://en.wikipedia.org/wiki/Sonny_Liston_vs._Cassius_Clay) (added to the sources line; the thread already cited the combined Liston article) |
| [/t/26](https://<server-ip-dashed>.sslip.io/t/26) | 300 | [Muhammad Ali vs. Sonny Liston](https://en.wikipedia.org/wiki/Muhammad_Ali_vs._Sonny_Liston) |

Facts only from those articles and the sources already cited on the thread. Where Wikipedia records a disagreement (Liston I shoulder / eye irritation; Liston II punch and count), the write-up says so and does not pick a side. Before-text is in `tNN-before.md` and `before-text.json`. Drafts are in `story-NN.md`. `tools/brand_lint.py --files` was clean on the new text.

Posts were edited through the admin API, then the new revisions were hidden. Ownership remains AliArchive (user id 2).

## Trust page

[/t/115 How we check our facts](https://<server-ip-dashed>.sslip.io/t/how-we-check-our-facts/115) in General. Draft: `trust-page.md`. Linked from the site footer and from a "Spotted an error? Suggest a correction with a source" line at the end of the five fight threads. Photo rules were not changed.
