/* GENERATED: do not edit. Source: frontend/ in the Clean Bean repository. Build: npm run build */
(() => {
  // js/nav.js
  (() => {
    const toggle = document.querySelector(".nav-toggle");
    const nav = toggle && document.getElementById(toggle.getAttribute("aria-controls"));
    if (!toggle || !nav) return;
    const label = toggle.querySelector(".nav-toggle__label");
    const header = toggle.closest(".site-header");
    const mobile = window.matchMedia("(max-width: 767px)");
    const inertTargets = [".skip-link", ".brand", "main", ".site-footer"].map((selector) => document.querySelector(selector)).filter(Boolean);
    const isOpen = () => toggle.getAttribute("aria-expanded") === "true";
    const subToggles = Array.from(nav.querySelectorAll(".submenu-toggle"));
    const openSubmenu = () => subToggles.find((btn) => btn.getAttribute("aria-expanded") === "true");
    const closeSubmenus = () => subToggles.forEach((btn) => btn.setAttribute("aria-expanded", "false"));
    function setOpen(open) {
      toggle.setAttribute("aria-expanded", String(open));
      nav.classList.toggle("is-open", open);
      document.body.classList.toggle("nav-open", open);
      if (label) label.textContent = open ? "Close" : "Menu";
      inertTargets.forEach((el) => {
        el.inert = open;
      });
      if (!open) closeSubmenus();
    }
    toggle.addEventListener("click", () => setOpen(!isOpen()));
    subToggles.forEach((btn) => {
      btn.addEventListener("click", () => {
        const wasOpen = btn.getAttribute("aria-expanded") === "true";
        closeSubmenus();
        btn.setAttribute("aria-expanded", String(!wasOpen));
      });
    });
    document.addEventListener("click", (event) => {
      if (openSubmenu() && !event.target.closest(".site-nav")) closeSubmenus();
    });
    document.addEventListener("keydown", (event) => {
      if (event.key !== "Escape") return;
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
    nav.addEventListener("click", (event) => {
      if (event.target.closest("a")) setOpen(false);
    });
    mobile.addEventListener("change", (event) => {
      closeSubmenus();
      if (!event.matches && isOpen()) setOpen(false);
      header.classList.remove("site-header--hidden");
    });
    let lastScrollY = window.scrollY;
    let scrollTicking = false;
    function updateHeaderVisibility() {
      const y = window.scrollY;
      if (!mobile.matches || isOpen() || y <= header.offsetHeight) {
        header.classList.remove("site-header--hidden");
      } else if (y > lastScrollY) {
        header.classList.add("site-header--hidden");
      } else if (y < lastScrollY) {
        header.classList.remove("site-header--hidden");
      }
      lastScrollY = y;
      scrollTicking = false;
    }
    window.addEventListener("scroll", () => {
      if (scrollTicking) return;
      scrollTicking = true;
      window.requestAnimationFrame(updateHeaderVisibility);
    }, { passive: true });
  })();
})();
