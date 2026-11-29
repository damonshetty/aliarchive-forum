// Accessibility fixes for server-rendered static pages (/about-style tab strip on
// /guidelines, /tos, /privacy). Pure DOM, no Discourse imports, so the same file is
// injected by a11y/harness.mjs to test against the real markup.

const STRIP_LABEL = "Site information";

// S2: Discourse renders <ul class="nav-pills" role="navigation">, which removes the
// list semantics (axe: listitem, aria-allowed-role) and adds a second unnamed
// navigation landmark (landmark-unique). Wrap it in a labelled <nav> instead.
export function fixNavPills(root = document) {
  root.querySelectorAll("ul.nav-pills[role='navigation']").forEach((ul) => {
    ul.removeAttribute("role");
    if (ul.parentElement?.matches("nav[data-aa-pills]")) return;
    const nav = root.createElement ? root.createElement("nav") : document.createElement("nav");
    nav.setAttribute("aria-label", STRIP_LABEL);
    nav.setAttribute("data-aa-pills", "");
    ul.replaceWith(nav);
    nav.append(ul);
    const active = ul.querySelector("a.active");
    if (active) active.setAttribute("aria-current", "page");
  });
}

// S3: static pages start at <h2>. Add a visible <h1> named after the active tab.
export function addStaticPageH1(root = document) {
  if (root.querySelector("h1")) return;
  const active = root.querySelector(".nav-pills a.active");
  const contents = root.querySelector("#main-outlet .contents, #main-outlet [itemprop='mainContentOfPage'], .static-page .contents");
  if (!active || !contents) return;
  const h1 = (root.createElement ? root : document).createElement("h1");
  h1.className = "aa-page-h1";
  h1.textContent = active.textContent.trim();
  contents.prepend(h1);
}

export function applyStaticPageFixes(root = document) {
  fixNavPills(root);
  addStaticPageH1(root);
}
