import { on } from "@ember/modifier";
import { apiInitializer } from "discourse/lib/api";

// Ali Archive: Google Analytics 4 behind a consent banner (UK GDPR / PECR).
//
// Rules this file keeps:
//  * Before the visitor presses Accept, NOTHING from Google is requested: no gtag.js,
//    no dataLayer, no cookies. (Full block, not "load it with consent denied".)
//  * Reject, or no answer, means the same thing: nothing loads.
//  * Consent Mode v2: all four signals default to "denied". Accept only grants
//    analytics_storage. ad_storage, ad_user_data and ad_personalization stay denied
//    forever, because we do not use advertising and the banner asks about analytics only.
//  * The choice is kept in this browser's localStorage (key below), for N days.
//  * Page views: GA4 "enhanced measurement" sends a page_view on load AND on every browser
//    history change (Discourse is a single-page app, so that covers route changes). We tested
//    this against the real property: it cannot be switched off with send_page_view:false, so we
//    do NOT send our own page_views (that would count every view twice).
//  * Privacy guard: on private or token URLs and on search results (see SKIP_PATH) we set Google's
//    official window['ga-disable-<ID>'] switch, so no hit is sent from those pages.
//    Known limit (tested, see experiments/): the first page_view AFTER leaving such a page still
//    carries it as page_referrer. GA's own "Redact data" setting for the query key "q" covers
//    the search-term case.

const STORAGE_KEY = "aa_consent_v1";
const ALL_DENIED = {
  analytics_storage: "denied",
  ad_storage: "denied",
  ad_user_data: "denied",
  ad_personalization: "denied",
};

// Pages whose URL contains a token, a private area, or a person's messages. Never sent to GA.
const SKIP_PATH =
  /^\/(admin|search|my|session|login|signup|invites|email|review|sidekiq|logs|message-bus|u\/(password-reset|activate-account|confirm-[a-z-]+|account-created|admin-login)|u\/[^/]+\/(messages|preferences|notifications|bookmarks|drafts))(\/|$)/i;

function readChoice() {
  try {
    const v = JSON.parse(window.localStorage.getItem(STORAGE_KEY) || "null");
    const ageDays = (Date.now() - v.ts) / 86400000;
    if (
      v &&
      v.v === 1 &&
      (v.analytics === "granted" || v.analytics === "denied") &&
      ageDays >= 0 &&
      ageDays < settings.consent_expiry_days
    ) {
      return v.analytics;
    }
  } catch (e) {
    // no stored choice, or storage blocked
  }
  return null;
}

function writeChoice(analytics) {
  try {
    window.localStorage.setItem(
      STORAGE_KEY,
      JSON.stringify({ v: 1, analytics, ts: Date.now() })
    );
  } catch (e) {
    // storage blocked: the choice just is not remembered
  }
}

function deleteGaCookies(id) {
  const names = ["_ga", "_gid", "_gat", `_ga_${id.replace(/^G-/, "")}`];
  const parts = window.location.hostname.split(".");
  const domains = [""];
  for (let i = 0; i < parts.length - 1; i++) {
    const d = parts.slice(i).join(".");
    domains.push(`; domain=${d}`, `; domain=.${d}`);
  }
  names.forEach((n) =>
    domains.forEach((d) => {
      document.cookie = `${n}=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/${d}`;
    })
  );
}

export default apiInitializer((api) => {
  const id = (settings.measurement_id || "").trim();
  if (!/^G-[A-Z0-9]{4,}$/.test(id)) {
    return; // no valid ID: no banner, no analytics
  }

  let choice = readChoice();
  let gaLoaded = false;
  let banner = null;

  // ---- Google tag -------------------------------------------------------
  function gtag() {
    // gtag.js needs the real `arguments` object, not an array
    window.dataLayer.push(arguments); // eslint-disable-line prefer-rest-params
  }

  function loadGa() {
    withdrawn = false;
    guard(null);
    if (gaLoaded) {
      gtag("consent", "update", { analytics_storage: "granted" });
      return;
    }
    gaLoaded = true;
    window.dataLayer = window.dataLayer || [];
    gtag("consent", "default", ALL_DENIED);
    gtag("consent", "update", { analytics_storage: "granted" });
    gtag("js", new Date());
    gtag("config", id, {
      send_page_view: false,
      allow_google_signals: false,
      allow_ad_personalization_signals: false,
      cookie_flags: "SameSite=Lax;Secure",
      cookie_expires: 34128000, // 13 months
    });
    const s = document.createElement("script");
    s.async = true;
    s.src = `https://www.googletagmanager.com/gtag/js?id=${encodeURIComponent(id)}`;
    s.onload = wrapHistory;
    document.head.appendChild(s);
  }

  function stopGa() {
    if (!gaLoaded) {
      return;
    }
    withdrawn = true;
    guard(null);
    gtag("consent", "update", ALL_DENIED);
    deleteGaCookies(id);
  }

  // Google's documented kill switch. True while the visitor has withdrawn consent or is on a
  // private / token URL.
  let withdrawn = false;
  function guard(pathname) {
    const path = (pathname || window.location.pathname).split(/[?#]/)[0];
    window[`ga-disable-${id}`] = withdrawn || SKIP_PATH.test(path);
  }

  // GA4 listens to pushState / replaceState / popstate. Our wrapper is installed AFTER gtag.js has
  // loaded, so it runs first and can flip the kill switch before GA sees the new URL.
  let historyWrapped = false;
  function wrapHistory() {
    if (historyWrapped) {
      return;
    }
    historyWrapped = true;
    ["pushState", "replaceState"].forEach((fn) => {
      const original = window.history[fn];
      window.history[fn] = function (state, title, url) {
        try {
          guard(url ? new URL(url, window.location.href).pathname : null);
        } catch (e) {
          guard(null);
        }
        return original.apply(this, arguments); // eslint-disable-line prefer-rest-params
      };
    });
    window.addEventListener("popstate", () => guard(null), true);
  }

  // ---- Banner -----------------------------------------------------------
  function el(tag, cls, text) {
    const e = document.createElement(tag);
    if (cls) {
      e.className = cls;
    }
    if (text) {
      e.textContent = text;
    }
    return e;
  }

  function buildBanner() {
    const root = el("div", "aa-consent");
    root.setAttribute("role", "region");
    root.setAttribute("aria-label", settings.banner_title);
    root.hidden = true;
    const inner = el("div", "aa-consent__inner");
    const copy = el("div", "aa-consent__copy");
    copy.append(
      el("p", "aa-consent__title", settings.banner_title),
      el("p", "aa-consent__text", settings.banner_text)
    );
    const current = el("p", "aa-consent__current");
    current.hidden = true;
    copy.append(current);
    const links = el("p", "aa-consent__links");
    [
      [settings.privacy_url, settings.privacy_label],
      [settings.cookie_notice_url, settings.cookie_notice_label],
    ].forEach(([href, label]) => {
      const a = el("a", null, label);
      a.href = href;
      links.append(a);
    });
    copy.append(links);

    const actions = el("div", "aa-consent__actions");
    // Same class, same order of importance: equal prominence.
    const accept = el("button", "aa-consent__btn", settings.accept_label);
    accept.type = "button";
    accept.dataset.choice = "granted";
    const reject = el("button", "aa-consent__btn", settings.reject_label);
    reject.type = "button";
    reject.dataset.choice = "denied";
    actions.append(accept, reject);
    inner.append(copy, actions);

    const close = el("button", "aa-consent__close", settings.close_label);
    close.type = "button";
    close.hidden = true;
    root.append(inner, close);

    accept.addEventListener("click", () => choose("granted"));
    reject.addEventListener("click", () => choose("denied"));
    close.addEventListener("click", hideBanner);
    root.addEventListener("keydown", (e) => {
      if (e.key === "Escape" && !close.hidden) {
        hideBanner();
      }
    });
    root._current = current;
    root._close = close;
    return root;
  }

  function showBanner(reopened) {
    if (!banner) {
      banner = buildBanner();
      document.body.append(banner);
    }
    const hasChoice = choice !== null;
    banner._close.hidden = !reopened || !hasChoice;
    banner._current.hidden = !hasChoice;
    banner._current.textContent =
      choice === "granted"
        ? settings.current_accepted_text
        : choice === "denied"
          ? settings.current_rejected_text
          : "";
    banner.hidden = false;
    if (reopened) {
      banner.querySelector(".aa-consent__btn").focus();
    }
  }

  function hideBanner() {
    if (banner) {
      banner.hidden = true;
    }
  }

  function choose(value) {
    const previous = choice;
    choice = value;
    writeChoice(value);
    hideBanner();
    if (value === "granted") {
      loadGa();
    } else if (previous === "granted") {
      stopGa();
    }
  }

  // ---- Wire up ----------------------------------------------------------
  if (choice === "granted") {
    loadGa();
  }

  const askIfNeeded = () => {
    if (choice === null) {
      showBanner(false);
    }
  };
  if ("requestIdleCallback" in window) {
    window.requestIdleCallback(askIfNeeded, { timeout: 1500 });
  } else {
    window.setTimeout(askIfNeeded, 300);
  }

  // Any link to #cookie-settings (for example in the Cookie Notice post) reopens the banner.
  document.addEventListener("click", (e) => {
    const a = e.target.closest && e.target.closest('a[href="#cookie-settings"]');
    if (a) {
      e.preventDefault();
      e.stopPropagation();
      showBanner(true);
    }
  }, true);

  // Footer link: always available, for anonymous and logged-in users.
  const reopen = () => showBanner(true);
  api.renderInOutlet(
    "below-footer",
    <template>
      <div class="aa-cookie-settings">
        <button type="button" class="aa-cookie-settings__link" {{on "click" reopen}}>
          {{settings.settings_link_label}}
        </button>
      </div>
    </template>
  );
});
