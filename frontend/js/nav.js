// Shared full-screen mobile nav controller, included on every page that
// carries the .site-header nav — public (#primary-nav) and member
// (#member-nav) alike. The two headers deliberately share markup (see
// docs/tier0/design-system.md), so one controller covers both by resolving the nav from the
// toggle's aria-controls. Guarded like auth.js, so it's safe to include
// anywhere; pages without a nav toggle just no-op.
(() => {
  const toggle = document.querySelector('.nav-toggle');
  const nav = toggle && document.getElementById(toggle.getAttribute('aria-controls'));
  if (!toggle || !nav) return;

  const label = toggle.querySelector('.nav-toggle__label');
  const header = toggle.closest('.site-header');
  const mobile = window.matchMedia('(max-width: 767px)');

  // Everything focusable that is NOT the toggle or the nav. The nav sits
  // inside .page/header, so .page itself can't be inerted — instead inert
  // the four elements around it. With these unreachable, the only tab stops
  // left while the overlay is open are the toggle and the nav links, so no
  // focus-trap loop is needed, and inert also hides the page from
  // assistive tech for modal-like semantics.
  const inertTargets = ['.skip-link', '.brand', 'main', '.site-footer']
    .map((selector) => document.querySelector(selector))
    .filter(Boolean);

  const isOpen = () => toggle.getAttribute('aria-expanded') === 'true';

  // Submenu disclosures (WAI disclosure-nav pattern): each parent keeps its
  // real link, and the adjacent chevron button owns the open state via
  // aria-expanded — CSS reads it through :has() to show the desktop dropdown
  // or expand the mobile accordion. Only one submenu open at a time.
  const subToggles = Array.from(nav.querySelectorAll('.submenu-toggle'));
  const openSubmenu = () => subToggles.find((btn) => btn.getAttribute('aria-expanded') === 'true');
  const closeSubmenus = () => subToggles.forEach((btn) => btn.setAttribute('aria-expanded', 'false'));

  function setOpen(open) {
    toggle.setAttribute('aria-expanded', String(open));
    nav.classList.toggle('is-open', open);
    document.body.classList.toggle('nav-open', open); // scroll lock, in CSS
    if (label) label.textContent = open ? 'Close' : 'Menu'; // the visible label is the accessible name
    inertTargets.forEach((el) => { el.inert = open; });
    if (!open) closeSubmenus(); // reopen with every accordion collapsed
  }

  toggle.addEventListener('click', () => setOpen(!isOpen()));

  subToggles.forEach((btn) => {
    btn.addEventListener('click', () => {
      const wasOpen = btn.getAttribute('aria-expanded') === 'true';
      closeSubmenus();
      btn.setAttribute('aria-expanded', String(!wasOpen));
    });
  });

  // Clicking anywhere outside the nav dismisses an open desktop dropdown
  // (inside the mobile overlay the nav covers the screen, so this no-ops)
  document.addEventListener('click', (event) => {
    if (openSubmenu() && !event.target.closest('.site-nav')) closeSubmenus();
  });

  // Escape peels back one layer at a time: an open submenu first (focus back
  // to its chevron), then the overlay itself (focus back to the toggle)
  document.addEventListener('keydown', (event) => {
    if (event.key !== 'Escape') return;
    const sub = openSubmenu();
    if (sub) {
      closeSubmenus();
      sub.focus();
      return;
    }
    if (isOpen()) {
      setOpen(false);
      toggle.focus();
    }
  });

  // Any link click closes the overlay — required for same-page anchor links
  // (e.g. contact.html's own Location/Opening times submenu entries), which
  // don't navigate away. Runs before the default action, so the scroll lock
  // is released before the browser scrolls.
  nav.addEventListener('click', (event) => {
    if (event.target.closest('a')) setOpen(false);
  });

  // Crossing the breakpoint either way resets nav state: back to desktop
  // while open would leave the scroll lock and inert applied to a page whose
  // nav is a plain header row again, and a dropdown left open on one side
  // shouldn't reappear pre-expanded on the other.
  mobile.addEventListener('change', (event) => {
    closeSubmenus();
    if (!event.matches && isOpen()) setOpen(false);
    header.classList.remove('site-header--hidden');
  });

  // Auto-hide/show the sticky mobile header on scroll (CSS pins it via
  // position: sticky — see style.css). Below 767px the header would
  // otherwise stay pinned on screen permanently and eat space, but hiding it
  // outright would strand the toggle with no way back to the nav short of
  // scrolling all the way to the top — so it hides on downward scroll and
  // reveals again on the very next upward scroll, or once back near the top.
  let lastScrollY = window.scrollY;
  let scrollTicking = false;

  function updateHeaderVisibility() {
    const y = window.scrollY;
    if (!mobile.matches || isOpen() || y <= header.offsetHeight) {
      header.classList.remove('site-header--hidden');
    } else if (y > lastScrollY) {
      header.classList.add('site-header--hidden'); // scrolling down
    } else if (y < lastScrollY) {
      header.classList.remove('site-header--hidden'); // scrolling up
    }
    lastScrollY = y;
    scrollTicking = false;
  }

  window.addEventListener('scroll', () => {
    if (scrollTicking) return;
    scrollTicking = true;
    window.requestAnimationFrame(updateHeaderVisibility);
  }, { passive: true });
})();
