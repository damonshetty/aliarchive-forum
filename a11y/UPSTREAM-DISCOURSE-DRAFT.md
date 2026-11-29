# Draft report for meta.discourse.org (not posted)

**Title:** Crawler (no-JS) view: accessibility issues in core templates (axe-core 4)

Discourse 2026.11.0-latest.1 (452a0dad). The no-JavaScript "crawler view" (served when the user agent contains "bot",
header `x-discourse-crawler-view: true`) is also what some assistive setups and text browsers get. axe-core 4 on a
lightly themed site reports these issues in core ERB markup that a theme cannot change:

| Page | axe rule | What it is |
|---|---|---|
| /guidelines, /tos, /privacy | listitem, aria-allowed-role | the about/faq/tos/privacy tab strip is `<ul role="navigation">` with `<li>` children, so the list role is lost |
| every page | landmark-unique | two navigation landmarks with no distinguishing label |
| most pages | page-has-heading-one | no `<h1>` (topic list, categories, static pages) |
| /about | image-alt | moderator/admin avatar `<img>` tags have no `alt` |
| /about | empty-table-header | stats table has an empty `<th>` |

Suggested fixes: `<nav aria-label="…"><ul>…</ul></nav>` for the tab strip; `aria-label` on each nav; an `<h1>` per page
(the static page title, "Latest topics", "Categories"); `alt="<username>"` on avatars; a visually hidden label for the empty
header cell.

In the JavaScript app these are already fine or are fixed by our theme (see the accompanying evidence), so this is only about the crawler view.
