import { apiInitializer } from "discourse/lib/api";
import { applyStaticPageFixes } from "../lib/aa-a11y-fixes";

// Runs after every route change. Static pages (/guidelines, /tos, /privacy) are
// server-rendered HTML inserted into the app, so they are patched after render.
export default apiInitializer((api) => {
  api.onPageChange(() => {
    requestAnimationFrame(() => applyStaticPageFixes(document));
  });
});
