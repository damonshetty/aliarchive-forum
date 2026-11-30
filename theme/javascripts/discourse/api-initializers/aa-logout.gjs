import Component from "@glimmer/component";
import { tracked } from "@glimmer/tracking";
import { on } from "@ember/modifier";
import { action } from "@ember/object";
import { service } from "@ember/service";
import { apiInitializer } from "discourse/lib/api";

// Visible "Log out" on the account pages Discourse can force a user onto
// (second-factor setup, required profile fields), where the normal user
// menu is not usable. Uses the standard session DELETE with the CSRF token.
// JSON-only requests are exempt from the forced redirects, so this works
// even before 2FA is set up.
const FORCED_ROUTES = ["preferences.second-factor", "preferences.profile"];

const XHR_HEADERS = {
  Accept: "application/json",
  "X-Requested-With": "XMLHttpRequest",
};

async function csrfToken() {
  const r = await fetch("/session/csrf", {
    credentials: "same-origin",
    headers: XHR_HEADERS,
  });
  if (!r.ok) {
    throw new Error(`csrf ${r.status}`);
  }
  return (await r.json()).csrf;
}

class AaLogoutBar extends Component {
  @service currentUser;
  @service router;
  @tracked busy = false;
  @tracked failed = false;

  get show() {
    return (
      !!this.currentUser && FORCED_ROUTES.includes(this.router.currentRouteName)
    );
  }

  @action
  async logOut() {
    this.busy = true;
    this.failed = false;
    try {
      const token = await csrfToken();
      const r = await fetch(
        `/session/${encodeURIComponent(this.currentUser.username)}`,
        {
          method: "DELETE",
          credentials: "same-origin",
          headers: { ...XHR_HEADERS, "X-CSRF-Token": token },
        }
      );
      if (!r.ok) {
        throw new Error(`logout ${r.status}`);
      }
      let to = "/";
      try {
        const data = await r.json();
        const url = data?.redirect_url;
        if (
          typeof url === "string" &&
          url.startsWith("/") &&
          !url.startsWith("//")
        ) {
          to = url;
        }
      } catch {
        // no JSON body: go home
      }
      window.location.href = to;
    } catch {
      this.failed = true;
      this.busy = false;
    }
  }

  <template>
    {{#if this.show}}
      <div class="aa-logout-bar">
        <span class="aa-logout-bar__text">Signed in as
          <strong>{{this.currentUser.username}}</strong></span>
        <button
          type="button"
          class="btn btn-default aa-logout-btn"
          disabled={{this.busy}}
          {{on "click" this.logOut}}
        >Log out</button>
        {{#if this.failed}}
          <span class="aa-logout-bar__error" role="alert">Log out failed.
            Please reload the page and try again.</span>
        {{/if}}
      </div>
    {{/if}}
  </template>
}

export default apiInitializer((api) => {
  api.renderInOutlet("above-main-container", AaLogoutBar);
});
