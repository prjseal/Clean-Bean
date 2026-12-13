// The PhotoSwipe lightbox init, shared by the homepage gallery teaser, the
// full gallery page, and sections.html's mosaic blocks. A page's primary
// grid is marked id="gallery"; any additional grid on the same page (e.g.
// sections.html's flipped mosaic and its home gallery-teaser copy) opts in
// with a data-lightbox attribute instead, since
// ids must stay unique. PhotoSwipe accepts a selector matching multiple
// gallery roots, so one init covers them all.
// Pages include gallery.js, not this file — that's a small loader that
// injects <script src="lightbox.js"> once a gallery grid nears the
// viewport, keeping PhotoSwipe's weight (the whole of this bundle) out of
// page load. Until it lands, the grid's plain <a href> links still open
// the full image — the same no-JS fallback the markup always had.
// (The mobile nav toggle lives in the shared nav.js.)
import PhotoSwipeLightbox from 'photoswipe/lightbox';
import PhotoSwipe from 'photoswipe';

(() => {
  const gallerySelector = '#gallery, [data-lightbox]';
  if (!document.querySelector(gallerySelector)) return;

  const lightbox = new PhotoSwipeLightbox({
    gallery: gallerySelector,
    children: 'a',
    pswpModule: PhotoSwipe,
  });

  // Surface each figure's <figcaption> inside the lightbox — PhotoSwipe
  // v5 shows no caption by default, and captions that exist in the grid
  // but vanish full-screen would read as a bug.
  lightbox.on('uiRegister', () => {
    lightbox.pswp.ui.registerElement({
      name: 'caption',
      appendTo: 'root',
      onInit: (el, pswp) => {
        pswp.on('change', () => {
          const figcaption = pswp.currSlide.data.element
            ?.closest('figure')
            ?.querySelector('figcaption');
          el.textContent = figcaption ? figcaption.textContent : '';
        });
      },
    });
  });

  lightbox.init();
})();
