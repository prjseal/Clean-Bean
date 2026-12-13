/* GENERATED: do not edit. Source: frontend/ in the Clean Bean repository. Build: npm run build */
(() => {
  // js/script.js
  (() => {
    const mapEl = document.getElementById("visit-map");
    if (!mapEl) return;
    const loadMap = () => {
      const script = document.createElement("script");
      script.src = "/clean-bean/map.js";
      document.body.append(script);
    };
    const whenVisible = (el, init) => {
      if (!("IntersectionObserver" in window)) {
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
        { rootMargin: "200px" }
      );
      observer.observe(el);
    };
    whenVisible(mapEl, loadMap);
  })();
  (() => {
    const newsletterForm = document.getElementById("newsletter-form");
    if (!newsletterForm) return;
    const newsletterStatus = document.querySelector(".newsletter__status");
    const joinButton = newsletterForm.querySelector(".btn--ink");
    const joinLabel = joinButton.querySelector(".btn__label");
    newsletterForm.addEventListener("submit", (event) => {
      event.preventDefault();
      const input = newsletterForm.elements.email;
      if (!input.checkValidity()) {
        newsletterStatus.textContent = "Please enter a valid email address.";
        input.focus();
        return;
      }
      joinButton.disabled = true;
      joinLabel.textContent = "Joining…";
      newsletterStatus.textContent = "";
      window.setTimeout(() => {
        newsletterStatus.textContent = "You're on the list.";
        joinLabel.textContent = "Join";
        joinButton.disabled = false;
        newsletterForm.reset();
      }, 600);
    });
  })();
  (() => {
    const form = document.getElementById("contact-form");
    if (!form) return;
    const status = form.querySelector(".auth-form__status");
    const sendButton = form.querySelector(".btn--ink");
    const sendLabel = sendButton.querySelector(".btn__label");
    const isLive = form.hasAttribute("action");
    form.addEventListener("submit", (event) => {
      if (!isLive) event.preventDefault();
      const invalid = Array.from(form.elements).find((el) => el.willValidate && !el.checkValidity());
      if (invalid) {
        event.preventDefault();
        status.textContent = invalid.validity.typeMismatch ? "Please enter a valid email address." : "Please fill in your name, email and a message.";
        invalid.focus();
        return;
      }
      if (isLive) {
        status.textContent = "";
        sendLabel.textContent = "Sending…";
        return;
      }
      sendButton.disabled = true;
      sendLabel.textContent = "Sending…";
      status.textContent = "";
      window.setTimeout(() => {
        sendButton.disabled = false;
        sendLabel.textContent = "Send message";
        status.textContent = "Front-end demo only — there's no server behind this yet, so your message hasn't actually been sent.";
        form.reset();
      }, 600);
    });
  })();
})();
