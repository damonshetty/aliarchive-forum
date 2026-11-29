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

export function safeLink(url, origin) {
  try {
    const u = new URL(url, origin);
    return u.origin === origin && (u.protocol === "https:" || u.protocol === "http:") ? u.href : null;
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
  const cites = Array.isArray(data.citations) ? data.citations : [];
  if (cites.length) {
    const list = el("ol", { class: "aa-ask-cites" });
    for (const c of cites) {
      const li = el("li");
      li.append(el("blockquote", {}, String(c.quote ?? "")));
      const meta = el("p", { class: "aa-ask-meta" });
      const href = safeLink(String(c.url ?? ""), origin);
      meta.append(document.createTextNode("Posted by " + String(c.username || "a member") + " in "));
      if (href) meta.append(el("a", { href }, String(c.title ?? "the topic")));
      else meta.append(document.createTextNode(String(c.title ?? "the topic")));
      li.append(meta);
      list.append(li);
    }
    out.append(list);
  }
  // Posts in a language the archive can't check: a label and the topic link, never an excerpt.
  const links = Array.isArray(data.links) ? data.links : [];
  if (links.length) {
    out.append(el("p", { class: "aa-ask-links-intro" }, "Also in the archive, not quoted because they couldn't be checked:"));
    const list = el("ul", { class: "aa-ask-links" });
    for (const l of links) {
      const li = el("li");
      const label = String(l.label || "A post by " + String(l.username || "a member") + ", not checked");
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
  const label = el("label", { for: id }, "Ask a question about Ali's fights. Answers are quotes from members' posts, with links.");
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
