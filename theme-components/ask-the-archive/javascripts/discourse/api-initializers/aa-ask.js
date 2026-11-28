import { apiInitializer } from "discourse/lib/api";
import { mount } from "../lib/aa-ask-ui";

// Put [wrap=aa-ask][/wrap] in a post (for example a pinned "Ask the Archive" topic) to show the box.
export default apiInitializer("1.8.0", (api) => {
  api.decorateCookedElement(
    (post) => {
      post.querySelectorAll('div[data-wrap="aa-ask"]').forEach((root) => {
        if (!root.dataset.aaAskMounted) {
          root.dataset.aaAskMounted = "1";
          mount(root);
        }
      });
    },
    { id: "aa-ask" }
  );
});
