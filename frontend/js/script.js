// Public-site JS: the visit-map loader, the newsletter form, and the
// contact form. Each handler guards on the element it needs (the same
// pattern as auth.js/member.js), so the one file is safe to include on any
// public page whatever mix of those features it carries — today that's
// index.html and sections.html (map + newsletter) and contact.html
// (map + contact form). The Leaflet map itself lives in map.js, loaded on
// demand below — Leaflet is by far the heaviest dependency, so it must
// never sit in this bundle.

// ----- Visit map loader -----
(() => {
  const mapEl = document.getElementById('visit-map');
  if (!mapEl) return;

  // The map code (map.js, which bundles Leaflet) loads — and OpenStreetMap
  // tiles are requested — only once the map is about to scroll into view.
  // The map sits far below the fold on every page that has one, so eager
  // loading spent Leaflet's whole bundle and tile bandwidth on visits that
  // never reached it — and made OSM a load-time third-party request
  // (privacy.html/cookies.html now promise it only fires on scroll; keep
  // them in sync if this changes).
  const loadMap = () => {
    const script = document.createElement('script');
    script.src = 'map.js';
    document.body.append(script);
  };

  const whenVisible = (el, init) => {
    if (!('IntersectionObserver' in window)) {
      init();
      return;
    }
    const observer = new IntersectionObserver(
      (entries) => {
        if (entries.some((entry) => entry.isIntersecting)) {
          observer.disconnect();
          init();
        }
      },
      { rootMargin: '200px' }
    );
    observer.observe(el);
  };

  whenVisible(mapEl, loadMap);
})();

// ----- Newsletter form -----
(() => {
  const newsletterForm = document.getElementById('newsletter-form');
  if (!newsletterForm) return;

  // the status region is the form's sibling, not a child of it
  const newsletterStatus = document.querySelector('.newsletter__status');
  const joinButton = newsletterForm.querySelector('.btn--ink');
  const joinLabel = joinButton.querySelector('.btn__label');

  newsletterForm.addEventListener('submit', (event) => {
    event.preventDefault();

    const input = newsletterForm.elements.email;
    if (!input.checkValidity()) {
      newsletterStatus.textContent = 'Please enter a valid email address.';
      input.focus();
      return;
    }

    joinButton.disabled = true;
    joinLabel.textContent = 'Joining…';
    newsletterStatus.textContent = '';

    window.setTimeout(() => {
      newsletterStatus.textContent = "You're on the list.";
      joinLabel.textContent = 'Join';
      joinButton.disabled = false;
      newsletterForm.reset();
    }, 600);
  });
})();

// ----- Contact form (contact.html) -----
(() => {
  const form = document.getElementById('contact-form');
  if (!form) return;

  const status = form.querySelector('.auth-form__status');
  const sendButton = form.querySelector('.btn--ink');
  const sendLabel = sendButton.querySelector('.btn__label');
  // Same live/simulated convention as auth.js: the Umbraco site's Razor form
  // has an action and posts for real after these checks; Tier 0's static
  // form has none and keeps the simulation below.
  const isLive = form.hasAttribute('action');

  form.addEventListener('submit', (event) => {
    if (!isLive) event.preventDefault();

    const invalid = Array.from(form.elements)
      .find((el) => el.willValidate && !el.checkValidity());
    if (invalid) {
      event.preventDefault();
      status.textContent = invalid.validity.typeMismatch
        ? 'Please enter a valid email address.'
        : 'Please fill in your name, email and a message.';
      invalid.focus();
      return;
    }

    if (isLive) {
      status.textContent = '';
      sendLabel.textContent = 'Sending…';
      return;
    }

    sendButton.disabled = true;
    sendLabel.textContent = 'Sending…';
    status.textContent = '';

    window.setTimeout(() => {
      sendButton.disabled = false;
      sendLabel.textContent = 'Send message';
      status.textContent = "Front-end demo only — there's no server behind this yet, so your message hasn't actually been sent.";
      form.reset();
    }, 600);
  });
})();
