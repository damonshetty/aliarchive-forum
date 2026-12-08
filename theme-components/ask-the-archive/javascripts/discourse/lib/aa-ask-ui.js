// Ask the Archive UI. Plain DOM, no framework, so the same file runs in the forum and in the test harness.
// Safety rules: every piece of server text goes in with textContent (never innerHTML); links are only
// followed if they point at this forum's own origin; one request at a time; no third-party requests.
export const ENDPOINT = "/ask-api/ask";
export const MAX = 300;

function el(tag, attrs = {}, text) {
  const e = document.createElement(tag);
  for (const [k, v] of Object.entries(attrs)) e.setAttribute(k, v);
  if (text != null) e.textContent = text;
  return e;
}

// Every link followed is exactly {origin}/t/{id}/{post_number}: never a slug (built from the member's topic title),
// query or fragment. "/t/some-title/7066/1" becomes "/t/7066/1"; "/t/some-title/7066" and "/t/7066" (a topic with no
// post number) become "/t/7066/1", its first post. Any other path gives null, and the link is shown as plain text.
export function stripSlug(pathname) {
  let m = /^\/t\/(?:[^/]+\/)?(\d+)\/(\d+)\/?$/.exec(pathname);
  if (m) return `/t/${m[1]}/${m[2]}`;
  m = /^\/t\/(?:[^/]*[^/0-9][^/]*\/)?(\d+)\/?$/.exec(pathname);
  return m ? `/t/${m[1]}/1` : null;
}

export function safeLink(url, origin) {
  try {
    const u = new URL(url, origin);
    if (u.origin !== origin || !(u.protocol === "https:" || u.protocol === "http:")) return null;
    const path = stripSlug(u.pathname);
    return path ? u.origin + path : null;
  } catch {
    return null;
  }
}

export function renderAnswer(out, data, origin) {
  out.replaceChildren();
  if (!data || typeof data.message !== "string") {
    out.append(el("p", { class: "aa-ask-msg" }, "Something went wrong. Please try again later."));
    return;
  }
  out.append(el("p", { class: "aa-ask-msg" }, data.message));
  // Round 9 (the owner's link design): nothing is quoted. Any "citations" in a response are ignored, never shown.
  // Each post the answer used is a link with a generic label and title; no member name, no excerpt.
  const links = Array.isArray(data.links) ? data.links : [];
  if (links.length) {
    const list = el("ul", { class: "aa-ask-links" });
    for (const l of links) {
      const li = el("li");
      const label = String(l.label || "A post in the archive");
      const href = safeLink(String(l.url ?? ""), origin);
      if (href) li.append(el("a", { href }, label));
      else li.append(document.createTextNode(label));
      if (l.title) li.append(document.createTextNode(" (" + String(l.title) + ")"));
      list.append(li);
    }
    out.append(list);
  }
  if (typeof data.note === "string") out.append(el("p", { class: "aa-ask-note" }, data.note));
}

export function mount(root, { fetchImpl = fetch, endpoint = ENDPOINT, origin = location.origin } = {}) {
  root.replaceChildren();
  root.classList.add("aa-ask");
  const id = "aa-ask-q-" + Math.random().toString(36).slice(2, 8);
  const form = el("form", { class: "aa-ask-form", role: "search", "aria-label": "Ask the Archive" });
  const label = el("label", { for: id }, "Ask a question about Ali's fights. Answers list matching posts in the archive, with links; nothing is quoted.");
  const input = el("input", { id, type: "text", maxlength: String(MAX), autocomplete: "off", required: "" });
  const button = el("button", { type: "submit", class: "btn btn-primary" }, "Ask");
  const out = el("div", { class: "aa-ask-out", "aria-live": "polite" });
  form.append(label, input, button);
  root.append(form, out);
  let busy = false;
  form.addEventListener("submit", async (ev) => {
    ev.preventDefault();
    const q = input.value.trim().slice(0, MAX);
    if (!q || busy) return;
    busy = true;
    button.disabled = true;
    out.replaceChildren(el("p", { class: "aa-ask-msg" }, "Searching the archive…"));
    try {
      const r = await fetchImpl(endpoint, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ question: q }),
        credentials: "omit",
      });
      if (r.status === 429) {
        out.replaceChildren(el("p", { class: "aa-ask-msg" }, "That's a lot of questions. Please wait a minute and try again."));
      } else {
        renderAnswer(out, await r.json(), origin);
      }
    } catch {
      out.replaceChildren(el("p", { class: "aa-ask-msg" }, "Ask the Archive isn't available right now."));
    } finally {
      busy = false;
      button.disabled = false;
    }
  });
  return { form, input, out };
}
