// Shared behaviour for the login/register/reset-password screens.
// Every handler below guards on the element it needs, so this one file can be
// included on every auth page without checking which page it's on.
//
// Live vs simulated forms: Tier 1's Razor pages wrap these same forms in
// BeginUmbracoForm, which always emits an action attribute — Tier 0's static
// forms never have one. Each form handler keys off form.hasAttribute('action'):
// live forms keep the client-side validation as progressive enhancement
// (invalid → preventDefault + the same error UI), then submit natively with a
// busy label (no preventDefault, no pre-submit disable — a disabled control
// wouldn't post); simulated forms behave exactly as before.

function setFieldError(input, errorEl, message) {
  if (message) {
    errorEl.textContent = message;
    errorEl.hidden = false;
    input.setAttribute('aria-invalid', 'true');
    input.setAttribute('aria-describedby', errorEl.id);
  } else {
    errorEl.hidden = true;
    errorEl.textContent = '';
    input.removeAttribute('aria-invalid');
    input.removeAttribute('aria-describedby');
  }
}

function passwordRequirementResults(value) {
  return {
    length: value.length >= 8,
    letter: /[a-zA-Z]/.test(value),
    number: /\d/.test(value),
  };
}

function passwordMeetsRequirements(value) {
  const results = passwordRequirementResults(value);
  return results.length && results.letter && results.number;
}

function confirmPasswordError(confirmValue, passwordValue) {
  if (confirmValue.length === 0) return 'Confirm your password.';
  if (confirmValue !== passwordValue) return 'Passwords don’t match.';
  return '';
}

// ----- Password show/hide toggles -----
document.querySelectorAll('.password-toggle').forEach((button) => {
  const input = document.getElementById(button.getAttribute('aria-controls'));
  if (!input) return;

  const label = button.querySelector('.visually-hidden');

  button.addEventListener('click', () => {
    const willShow = input.type === 'password';
    input.type = willShow ? 'text' : 'password';
    button.setAttribute('aria-pressed', String(willShow));
    label.textContent = willShow ? 'Hide password' : 'Show password';
  });
});

// ----- Live password requirement checklists -----
document.querySelectorAll('[data-requirements-for]').forEach((list) => {
  const input = document.getElementById(list.getAttribute('data-requirements-for'));
  if (!input) return;

  const items = list.querySelectorAll('.requirement');

  const update = () => {
    const results = passwordRequirementResults(input.value);
    items.forEach((item) => {
      const met = Boolean(results[item.dataset.requirement]);
      item.classList.toggle('is-met', met);
      item.querySelector('.requirement__status').textContent = met ? 'met' : 'not yet met';
    });
  };

  input.addEventListener('input', update);
  update();
});

// ----- Shared helper: run a fake network delay, toggling a submit button -----
function simulateSubmit(button, busyLabel, done) {
  const label = button.querySelector('.btn__label');
  const restLabel = label.textContent;
  button.disabled = true;
  label.textContent = busyLabel;

  window.setTimeout(() => {
    button.disabled = false;
    label.textContent = restLabel;
    done();
  }, 600);
}

// ----- Login form -----
(() => {
  const form = document.getElementById('login-form');
  if (!form) return;

  const emailInput = form.elements.email;
  const emailError = document.getElementById('login-email-error');
  const passwordInput = form.elements.password;
  const passwordError = document.getElementById('login-password-error');
  const status = form.querySelector('.auth-form__status');
  const submitButton = form.querySelector('.auth-form__submit');

  const isLive = form.hasAttribute('action');

  form.addEventListener('submit', (event) => {
    if (!isLive) event.preventDefault();

    const emailValid = emailInput.checkValidity();
    setFieldError(emailInput, emailError, emailValid ? '' : 'Enter a valid email address.');

    const passwordValid = passwordInput.value.length > 0;
    setFieldError(passwordInput, passwordError, passwordValid ? '' : 'Enter your password.');

    if (!emailValid) { event.preventDefault(); emailInput.focus(); return; }
    if (!passwordValid) { event.preventDefault(); passwordInput.focus(); return; }

    status.textContent = '';
    if (isLive) {
      submitButton.querySelector('.btn__label').textContent = 'Logging in…';
      return;
    }
    simulateSubmit(submitButton, 'Logging in…', () => {
      status.textContent = "Front-end demo only — there's no server behind this yet, so you haven't actually been signed in.";
    });
  });
})();

// ----- Register form -----
(() => {
  const form = document.getElementById('register-form');
  if (!form) return;

  const nameInput = form.elements.name;
  const nameError = document.getElementById('register-name-error');
  const emailInput = form.elements.email;
  const emailError = document.getElementById('register-email-error');
  const passwordInput = form.elements.password;
  const passwordError = document.getElementById('register-password-error');
  const confirmInput = form.elements['confirm-password'];
  const confirmError = document.getElementById('register-confirm-password-error');
  const termsInput = form.elements.terms;
  const termsError = document.getElementById('register-terms-error');
  const status = form.querySelector('.auth-form__status');
  const submitButton = form.querySelector('.auth-form__submit');

  const isLive = form.hasAttribute('action');

  form.addEventListener('submit', (event) => {
    if (!isLive) event.preventDefault();

    const nameValid = nameInput.value.trim().length > 0;
    setFieldError(nameInput, nameError, nameValid ? '' : 'Enter your name.');

    const emailValid = emailInput.checkValidity();
    setFieldError(emailInput, emailError, emailValid ? '' : 'Enter a valid email address.');

    const passwordValid = passwordMeetsRequirements(passwordInput.value);
    setFieldError(passwordInput, passwordError, passwordValid ? '' : 'Password doesn’t meet the requirements below.');

    const confirmMessage = confirmPasswordError(confirmInput.value, passwordInput.value);
    setFieldError(confirmInput, confirmError, confirmMessage);
    const confirmValid = !confirmMessage;

    const termsValid = termsInput.checked;
    setFieldError(termsInput, termsError, termsValid ? '' : 'You need to agree before creating an account.');

    if (!nameValid) { event.preventDefault(); nameInput.focus(); return; }
    if (!emailValid) { event.preventDefault(); emailInput.focus(); return; }
    if (!passwordValid) { event.preventDefault(); passwordInput.focus(); return; }
    if (!confirmValid) { event.preventDefault(); confirmInput.focus(); return; }
    if (!termsValid) { event.preventDefault(); termsInput.focus(); return; }

    status.textContent = '';
    if (isLive) {
      submitButton.querySelector('.btn__label').textContent = 'Creating account…';
      return;
    }
    simulateSubmit(submitButton, 'Creating account…', () => {
      status.textContent = "Front-end demo only — there's no server behind this yet, so no account has been created.";
    });
  });

  confirmInput.addEventListener('input', () => {
    if (confirmInput.value.length === 0) {
      setFieldError(confirmInput, confirmError, '');
      return;
    }
    setFieldError(confirmInput, confirmError, confirmPasswordError(confirmInput.value, passwordInput.value));
  });
})();

// ----- Forgot password form -----
(() => {
  const form = document.getElementById('forgot-password-form');
  if (!form) return;

  const emailInput = form.elements.email;
  const emailError = document.getElementById('forgot-email-error');
  const submitButton = form.querySelector('.auth-form__submit');

  const isLive = form.hasAttribute('action');

  form.addEventListener('submit', (event) => {
    if (!isLive) event.preventDefault();

    const emailValid = emailInput.checkValidity();
    setFieldError(emailInput, emailError, emailValid ? '' : 'Enter a valid email address.');
    if (!emailValid) { event.preventDefault(); emailInput.focus(); return; }

    if (isLive) {
      submitButton.querySelector('.btn__label').textContent = 'Sending…';
      return;
    }
    simulateSubmit(submitButton, 'Sending…', () => {
      window.location.href = 'check-email.html?email=' + encodeURIComponent(emailInput.value);
    });
  });
})();

// ----- Check email screen -----
(() => {
  const addressEl = document.getElementById('check-email-address');
  if (!addressEl) return;

  const params = new URLSearchParams(window.location.search);
  const email = params.get('email');
  if (email) addressEl.textContent = email;

  const resendButton = document.getElementById('resend-button');
  const resendStatus = document.getElementById('resend-status');
  const label = resendButton.querySelector('.btn__label');
  let cooldown = 0;
  let timer = null;

  const tick = () => {
    cooldown -= 1;
    if (cooldown <= 0) {
      window.clearInterval(timer);
      resendButton.disabled = false;
      label.textContent = 'Resend email';
      return;
    }
    label.textContent = `Resend email (${cooldown}s)`;
  };

  resendButton.addEventListener('click', () => {
    resendStatus.textContent = 'Email resent.';
    resendButton.disabled = true;
    cooldown = 30;
    label.textContent = `Resend email (${cooldown}s)`;
    timer = window.setInterval(tick, 1000);
  });
})();

// ----- Reset password form -----
(() => {
  const form = document.getElementById('reset-password-form');
  if (!form) return;

  const passwordInput = form.elements.password;
  const passwordError = document.getElementById('reset-password-new-error');
  const confirmInput = form.elements['confirm-password'];
  const confirmError = document.getElementById('reset-password-confirm-error');
  const submitButton = form.querySelector('.auth-form__submit');

  const isLive = form.hasAttribute('action');

  form.addEventListener('submit', (event) => {
    if (!isLive) event.preventDefault();

    const passwordValid = passwordMeetsRequirements(passwordInput.value);
    setFieldError(passwordInput, passwordError, passwordValid ? '' : 'Password doesn’t meet the requirements below.');

    const confirmMessage = confirmPasswordError(confirmInput.value, passwordInput.value);
    setFieldError(confirmInput, confirmError, confirmMessage);
    const confirmValid = !confirmMessage;

    if (!passwordValid) { event.preventDefault(); passwordInput.focus(); return; }
    if (!confirmValid) { event.preventDefault(); confirmInput.focus(); return; }

    if (isLive) {
      submitButton.querySelector('.btn__label').textContent = 'Resetting…';
      return;
    }
    simulateSubmit(submitButton, 'Resetting…', () => {
      window.location.href = 'reset-success.html';
    });
  });

  confirmInput.addEventListener('input', () => {
    if (confirmInput.value.length === 0) {
      setFieldError(confirmInput, confirmError, '');
      return;
    }
    setFieldError(confirmInput, confirmError, confirmPasswordError(confirmInput.value, passwordInput.value));
  });
})();
