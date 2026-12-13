/* GENERATED: do not edit. Source: frontend/ in the Clean Bean repository. Build: npm run build */
(() => {
  // js/gallery.js
  (() => {
    const roots = document.querySelectorAll("#gallery, [data-lightbox]");
    if (!roots.length) return;
    let loaded = false;
    const loadLightbox = () => {
      if (loaded) return;
      loaded = true;
      const script = document.createElement("script");
      script.src = "/clean-bean/lightbox.js";
      document.body.append(script);
    };
    if (!("IntersectionObserver" in window)) {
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
      { rootMargin: "600px" }
    );
    roots.forEach((root) => observer.observe(root));
  })();
})();
