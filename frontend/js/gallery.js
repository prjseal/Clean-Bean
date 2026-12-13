// Loader for the PhotoSwipe lightbox: pages with a gallery include this
// tiny file, and the real init (lightbox.js, which bundles all of
// PhotoSwipe) is injected only once a gallery grid is about to scroll into
// view — the same on-demand pattern as script.js's map loader. Grids are
// plain <a href="full-image"> links underneath, so a click that lands
// before lightbox.js does simply opens the image, exactly like the no-JS
// fallback. The generous rootMargin makes that window effectively
// unreachable by a real scroll-and-click.
(() => {
  const roots = document.querySelectorAll('#gallery, [data-lightbox]');
  if (!roots.length) return;

  let loaded = false;
  const loadLightbox = () => {
    if (loaded) return;
    loaded = true;
    const script = document.createElement('script');
    script.src = 'lightbox.js';
    document.body.append(script);
  };

  if (!('IntersectionObserver' in window)) {
    loadLightbox();
    return;
  }

  const observer = new IntersectionObserver(
    (entries) => {
      if (entries.some((entry) => entry.isIntersecting)) {
        observer.disconnect();
        loadLightbox();
      }
    },
    { rootMargin: '600px' }
  );
  roots.forEach((root) => observer.observe(root));
})();
