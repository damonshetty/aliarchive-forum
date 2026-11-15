import { apiInitializer } from "discourse/lib/api";

const AaFooter = <template>
  <footer class="aa-footer" role="contentinfo">
    <p>
      <strong>Ali Archive is an unofficial, non-commercial fan site.</strong>
      It is not affiliated with, endorsed by or sponsored by Muhammad Ali Enterprises, Authentic Brands Group, or the Ali family or estate.
      <a href="/t/how-we-check-our-facts/115">How we check our facts</a>
      ·
      <a href="/c/legal/12">Legal &amp; takedown</a>
    </p>
  </footer>
</template>;

export default apiInitializer((api) => {
  api.renderInOutlet("below-footer", AaFooter);
});
