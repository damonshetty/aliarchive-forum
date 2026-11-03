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

const ANNIV = [[10, 29, 1960, "Tunney Hunsaker", "W", "UD", "/t/fight-record-explorer-filter-all-61-fights/68"], [12, 27, 1960, "Herb Siler", "W", "TKO", "/t/fight-record-explorer-filter-all-61-fights/68"], [1, 17, 1961, "Tony Esperti", "W", "TKO", "/t/fight-record-explorer-filter-all-61-fights/68"], [2, 7, 1961, "Jim Robinson", "W", "KO", "/t/fight-record-explorer-filter-all-61-fights/68"], [2, 21, 1961, "Donnie Fleeman", "W", "RTD", "/t/fight-record-explorer-filter-all-61-fights/68"], [4, 19, 1961, "LaMar Clark", "W", "KO", "/t/fight-record-explorer-filter-all-61-fights/68"], [6, 26, 1961, "Duke Sabedong", "W", "UD", "/t/fight-record-explorer-filter-all-61-fights/68"], [7, 22, 1961, "Alonzo Johnson", "W", "UD", "/t/fight-record-explorer-filter-all-61-fights/68"], [10, 7, 1961, "Alex Miteff", "W", "TKO", "/t/fight-record-explorer-filter-all-61-fights/68"], [11, 29, 1961, "Willi Besmanoff", "W", "TKO", "/t/fight-record-explorer-filter-all-61-fights/68"], [2, 10, 1962, "Sonny Banks", "W", "TKO", "/t/fight-record-explorer-filter-all-61-fights/68"], [2, 28, 1962, "Don Warner", "W", "TKO", "/t/fight-record-explorer-filter-all-61-fights/68"], [4, 23, 1962, "George Logan", "W", "TKO", "/t/fight-record-explorer-filter-all-61-fights/68"], [5, 19, 1962, "Billy Daniels", "W", "TKO", "/t/fight-record-explorer-filter-all-61-fights/68"], [7, 20, 1962, "Alejandro Lavorante", "W", "KO", "/t/fight-record-explorer-filter-all-61-fights/68"], [11, 15, 1962, "Archie Moore", "W", "TKO", "/t/clay-vs-archie-moore-1962/23"], [1, 24, 1963, "Charlie Powell", "W", "KO", "/t/fight-record-explorer-filter-all-61-fights/68"], [3, 13, 1963, "Doug Jones", "W", "UD", "/t/clay-vs-doug-jones-1963-the-close-call-at-the-garden/73"], [6, 18, 1963, "Henry Cooper", "W", "TKO", "/t/clay-vs-henry-cooper-i-1963/24"], [2, 25, 1964, "Sonny Liston", "W", "RTD", "/t/clay-vs-sonny-liston-i-1964/25"], [5, 25, 1965, "Sonny Liston", "W", "KO", "/t/ali-vs-liston-ii-the-phantom-punch-1965/26"], [11, 22, 1965, "Floyd Patterson", "W", "TKO", "/t/ali-vs-floyd-patterson-i-1965/27"], [3, 29, 1966, "George Chuvalo", "W", "UD", "/t/ali-vs-george-chuvalo-i-1966-15-rounds-in-toronto/74"], [5, 21, 1966, "Henry Cooper", "W", "TKO", "/t/ali-vs-henry-cooper-ii-1966/28"], [8, 6, 1966, "Brian London", "W", "KO", "/t/ali-vs-brian-london-1966-three-rounds-at-earls-court/88"], [9, 10, 1966, "Karl Mildenberger", "W", "TKO", "/t/ali-vs-karl-mildenberger-1966-the-first-southpaw-challenger/89"], [11, 14, 1966, "Cleveland Williams", "W", "TKO", "/t/ali-vs-cleveland-williams-1966/48"], [2, 6, 1967, "Ernie Terrell", "W", "UD", "/t/ali-vs-ernie-terrell-whats-my-name-1967/29"], [3, 22, 1967, "Zora Folley", "W", "KO", "/t/ali-vs-zora-folley-1967-the-last-fight-before-exile/75"], [10, 26, 1970, "Jerry Quarry", "W", "RTD", "/t/ali-vs-jerry-quarry-i-the-comeback-1970/30"], [12, 7, 1970, "Oscar Bonavena", "W", "TKO", "/t/ali-vs-oscar-bonavena-the-comeback-1970/49"], [3, 8, 1971, "Joe Frazier", "L", "UD", "/t/fight-of-the-century-ali-vs-joe-frazier-i-1971/31"], [7, 26, 1971, "Jimmy Ellis", "W", "TKO", "/t/ali-vs-jimmy-ellis-1971-when-dundee-worked-the-other-corner/90"], [11, 17, 1971, "Buster Mathis", "W", "UD", "/t/ali-vs-buster-mathis-1971-the-points-win-in-houston/91"], [12, 26, 1971, "J\u00fcrgen Blin", "W", "KO", "/t/fight-record-explorer-filter-all-61-fights/68"], [4, 1, 1972, "Mac Foster", "W", "UD", "/t/fight-record-explorer-filter-all-61-fights/68"], [5, 1, 1972, "George Chuvalo", "W", "UD", "/t/fight-record-explorer-filter-all-61-fights/68"], [6, 27, 1972, "Jerry Quarry", "W", "TKO", "/t/fight-record-explorer-filter-all-61-fights/68"], [7, 19, 1972, "Alvin Lewis", "W", "TKO", "/t/fight-record-explorer-filter-all-61-fights/68"], [9, 20, 1972, "Floyd Patterson", "W", "RTD", "/t/ali-vs-floyd-patterson-ii-1972-pattersons-last-fight/92"], [11, 21, 1972, "Bob Foster", "W", "KO", "/t/ali-vs-bob-foster-1972-the-light-heavyweight-champion-steps-up/93"], [2, 14, 1973, "Joe Bugner", "W", "UD", "/t/ali-vs-joe-bugner-i-ii-1973-1975-las-vegas-and-kuala-lumpur/76"], [3, 31, 1973, "Ken Norton", "L", "SD", "/t/ali-vs-ken-norton-i-ii-1973/32"], [9, 10, 1973, "Ken Norton", "W", "SD", "/t/ali-vs-ken-norton-i-ii-1973/32"], [10, 20, 1973, "Rudie Lubbers", "W", "UD", "/t/fight-record-explorer-filter-all-61-fights/68"], [1, 28, 1974, "Joe Frazier", "W", "UD", "/t/ali-vs-joe-frazier-ii-1974/33"], [10, 30, 1974, "George Foreman", "W", "KO", "/t/rumble-in-the-jungle-ali-vs-george-foreman-1974/34"], [3, 24, 1975, "Chuck Wepner", "W", "TKO", "/t/ali-vs-chuck-wepner-1975-the-fight-that-inspired-rocky/77"], [5, 16, 1975, "Ron Lyle", "W", "TKO", "/t/ali-vs-ron-lyle-1975-behind-on-the-cards-then-round-11/78"], [7, 1, 1975, "Joe Bugner", "W", "UD", "/t/ali-vs-joe-bugner-i-ii-1973-1975-las-vegas-and-kuala-lumpur/76"], [10, 1, 1975, "Joe Frazier", "W", "RTD", "/t/thrilla-in-manila-ali-vs-frazier-iii-1975/35"], [2, 20, 1976, "Jean-Pierre Coopman", "W", "KO", "/t/ali-vs-jean-pierre-coopman-1976-the-title-fight-in-puerto-rico/94"], [4, 30, 1976, "Jimmy Young", "W", "UD", "/t/ali-vs-jimmy-young-1976-the-decision-the-crowd-booed/95"], [5, 24, 1976, "Richard Dunn", "W", "TKO", "/t/ali-vs-richard-dunn-1976-alis-last-stoppage-win/96"], [9, 28, 1976, "Ken Norton", "W", "UD", "/t/ali-vs-ken-norton-iii-1976/36"], [5, 16, 1977, "Alfredo Evangelista", "W", "UD", "/t/ali-vs-alfredo-evangelista-1977-15-hard-rounds/97"], [9, 29, 1977, "Earnie Shavers", "W", "UD", "/t/ali-vs-earnie-shavers-1977-survival-and-a-last-round-rally/79"], [2, 15, 1978, "Leon Spinks", "L", "SD", "/t/ali-vs-leon-spinks-i-ii-1978/37"], [9, 15, 1978, "Leon Spinks", "W", "UD", "/t/ali-vs-leon-spinks-i-ii-1978/37"], [10, 2, 1980, "Larry Holmes", "L", "RTD", "/t/ali-vs-larry-holmes-the-last-hurrah-1980/38"], [12, 11, 1981, "Trevor Berbick", "L", "UD", "/t/drama-in-bahama-ali-vs-trevor-berbick-1981/39"]];
const MONTHS = ["Jan","Feb","Mar","Apr","May","Jun","Jul","Aug","Sep","Oct","Nov","Dec"];
function nextAnniversary() {
  const now = new Date(); const y = now.getFullYear();
  const today = new Date(y, now.getMonth(), now.getDate());
  let best = null, bestDays = 999;
  for (const f of ANNIV) {
    let d = new Date(y, f[0] - 1, f[1]); if (d < today) d = new Date(y + 1, f[0] - 1, f[1]);
    const days = Math.round((d - today) / 86400000);
    if (days < bestDays) { bestDays = days; best = f; }
  }
  const [m, day, yr, opp, res, meth, url] = best;
  const when = bestDays === 0 ? "Today" : bestDays === 1 ? "Tomorrow" : `In ${bestDays} days`;
  return { when, date: `${day} ${MONTHS[m - 1]} ${yr}`, text: `${res === "W" ? "beat" : "lost to"} ${opp} (${meth})`, years: y + (new Date(y, m - 1, day) < today ? 1 : 0) - yr, url };
}

class AaHero extends Component {
  anniv = nextAnniversary();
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
        <h1><span>61 fights.</span><br />One fan archive.</h1>
        <p>Every fight, every round, every word. Fight stats, stories, quotes and photos of Muhammad Ali — built by fans, for fans.</p>
        <div class="aa-buttons">
          <a class="aa-btn primary" href="/t/the-big-fights-alis-most-famous-bouts/40">The Big Fights</a>
          <a class="aa-btn" href="/t/complete-professional-record-61-fights/22">Full Record (61)</a>
          <a class="aa-btn" href="/t/famous-muhammad-ali-quotes/42">Quotes</a>
          <a class="aa-btn" href="/c/memorabilia/photo-archive/13">Photo Archive</a>
          <a class="aa-btn" href="/t/fight-record-explorer-filter-all-61-fights/68">Record Explorer</a>
          <a class="aa-btn" href="/t/rivals-frazier-norton-and-every-man-ali-fought-twice/69">Rivals</a>
          <a class="aa-btn" href="/t/107">Opponents A–Z</a>
          <a class="aa-btn" href="/t/start-here-welcome-to-ali-archive/72">Start Here</a>
          <a class="aa-btn" href="/t/quizzes-test-your-muhammad-ali-knowledge-10-20-and-30-questions/87">Quizzes</a>
          <a class="aa-btn" href="/t/games-daily-ali-puzzle-higher-or-lower-and-who-said-it/102">Games</a>
          <a class="aa-btn" href="/t/weigh-in-guess-alis-weight-on-fight-day/103">Weigh-In</a>
        </div>
      </section>
      <a class="aa-anniv" href={{this.anniv.url}}>
        <span class="aa-anniv-when">{{this.anniv.when}}</span>
        <span>{{this.anniv.years}} years since Ali {{this.anniv.text}} on {{this.anniv.date}}</span>
        <span class="aa-anniv-go" aria-hidden="true">→</span>
      </a>
      <h2 class="aa-section-title">The Big Fights</h2>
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
