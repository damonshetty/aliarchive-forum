import Component from "@glimmer/component";
import { service } from "@ember/service";
import { apiInitializer } from "discourse/lib/api";

const FIGHTS = [
  { url: "/t/clay-vs-sonny-liston-i-1964/25", year: "1964", place: "Miami Beach", title: "Clay vs Liston", sub: "I shook up the world" },
  { url: "/t/ali-vs-cleveland-williams-1966/48", year: "1966", place: "Houston", title: "Ali vs Cleveland Williams", sub: "Peak Ali" },
  { url: "/t/ali-vs-jerry-quarry-i-the-comeback-1970/30", year: "1970", place: "Atlanta", title: "The Comeback", sub: "Quarry & Bonavena" },
  { url: "/t/fight-of-the-century-ali-vs-joe-frazier-i-1971/31", year: "1971", place: "Madison Sq Garden", title: "Ali vs Frazier", sub: "Fight of the Century" },
  { url: "/t/ali-vs-ken-norton-i-ii-1973/32", year: "1973", place: "San Diego", title: "Ali vs Norton", sub: "The broken jaw" },
  { url: "/t/rumble-in-the-jungle-ali-vs-george-foreman-1974/34", year: "1974", place: "Kinshasa", title: "Ali vs Foreman", sub: "Rumble in the Jungle" },
  { url: "/t/thrilla-in-manila-ali-vs-frazier-iii-1975/35", year: "1975", place: "Manila", title: "Ali vs Frazier III", sub: "Thrilla in Manila" },
  { url: "/t/ali-vs-leon-spinks-i-ii-1978/37", year: "1978", place: "New Orleans", title: "Ali vs Spinks", sub: "Three-time champion" },
];

class AaHero extends Component {
  @service router;
  get show() {
    const r = this.router.currentRouteName || "";
    const url = this.router.currentURL || "";
    return (r === "discovery.latest" || r === "discovery.categories" || r === "discovery.top" || r === "discovery.index") && (url === "/" || url.startsWith("/?"));
  }
  <template>
    {{#if this.show}}
      <section class="aa-hero">
        <div class="aa-kicker">The unofficial fan archive</div>
        <h1>The <span>Greatest</span><br />of All Time</h1>
        <p>Every fight, every round, every word. Fight stats, stories, quotes and photos of Muhammad Ali — built by fans, for fans.</p>
        <div class="aa-buttons">
          <a class="aa-btn primary" href="/t/muhammad-alis-famous-fights/40">Famous Fights</a>
          <a class="aa-btn" href="/t/complete-professional-record-61-fights/22">Full Record (61)</a>
          <a class="aa-btn" href="/t/famous-muhammad-ali-quotes/42">Quotes</a>
          <a class="aa-btn" href="/c/memorabilia/photo-archive/13">Photo Archive</a>
          <a class="aa-btn" href="/t/fight-record-explorer-filter-all-61-fights/68">Record Explorer</a>
          <a class="aa-btn" href="/t/rivals-frazier-norton-and-every-man-ali-fought-twice/69">Rivals</a>
          <a class="aa-btn" href="/t/start-here-welcome-to-ali-archive/72">Start Here</a>
        </div>
      </section>
      <h2 class="aa-section-title">Greatest Fights</h2>
      <div class="aa-cards">
        {{#each FIGHTS as |f|}}
          <a class="aa-card" href={{f.url}} data-year={{f.year}}>
            <span class="aa-tag">{{f.year}} · {{f.place}}</span>
            <h3>{{f.title}}</h3>
            <span class="aa-sub">{{f.sub}}</span>
          </a>
        {{/each}}
      </div>
    {{/if}}
  </template>
}

export default apiInitializer((api) => {
  api.renderInOutlet("discovery-list-container-top", AaHero);
});
