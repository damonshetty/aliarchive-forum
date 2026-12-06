import { apiInitializer } from "discourse/lib/api";

// Ali Archive games: [wrap=aa-game id=fotd|hilo|who|weigh|heavier][/wrap]. The games themselves are in the theme asset
// "gamescode" (theme/assets/gamescode.js) and their data in "gamesdata". Both are fetched only when a cooked post has a
// game block, so the games add nothing to any other page. The script element is created by this (nonced) theme script,
// which the site's CSP ('strict-dynamic') allows; the asset is served from this site's own /uploads as text/javascript.
let loading = null;
function loadGames() {
  return (loading ||= new Promise((resolve, reject) => {
    if (window.AAGames) return resolve(window.AAGames);
    const s = document.createElement("script");
    s.src = settings.theme_uploads.gamescode;
    s.async = true;
    s.onload = () => (window.AAGames ? resolve(window.AAGames) : reject(new Error("games code did not load")));
    s.onerror = () => reject(new Error("games code did not load"));
    document.head.append(s);
  }).catch((e) => { loading = null; throw e; }));
}

export default apiInitializer((api) => {
  api.decorateCookedElement((elem) => {
    const nodes = elem.querySelectorAll('[data-wrap="aa-game"]');
    if (!nodes.length) return;
    loadGames().then((G) => G.mount(nodes, settings.theme_uploads.gamesdata)).catch(() => nodes.forEach((n) => {
      n.textContent = "This game didn't load. Refresh the page to try again.";
    }));
  }, { id: "aa-games" });
});
