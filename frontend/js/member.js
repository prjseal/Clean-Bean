// Shared behaviour for the logged-in member screens (dashboard, messages,
// usual order). Every handler guards on the element it needs, so this one
// file can be included on every member page without checking which page it's
// on. (The mobile nav toggle lives in the shared nav.js.)
//
// The usual-order form follows auth.js's live/simulated convention: Tier 1's
// Razor page wraps it in BeginUmbracoForm (always an action attribute), so
// it submits natively with a busy label; Tier 0's static form has no action
// and keeps simulating. The Place Order page's #order-form (Tier 1 only) and
// the messages compose form follow the same convention: on the Umbraco site
// they post for real (orders and messages are stored in custom tables);
// Tier 0's compose form and its dashboard order button simulate.

// ----- Shared helper: run a fake network delay, toggling a submit button -----
function simulateMemberSubmit(button, busyLabel, done) {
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

// ----- Dashboard: "Order your usual" button -----
(() => {
  const button = document.getElementById('order-usual-button');
  if (!button) return;

  const status = button.parentElement.querySelector('.dashboard-card__status');

  button.addEventListener('click', () => {
    status.textContent = '';
    simulateMemberSubmit(button, 'Placing order…', () => {
      status.textContent = "Front-end demo only — there's no server behind this yet, so nothing has actually been ordered.";
    });
  });
})();

// ----- Place order: order form (Tier 1's /place-order page) -----
(() => {
  const form = document.getElementById('order-form');
  if (!form) return;

  const status = form.querySelector('.usual-form__status');
  const submitButton = form.querySelector('.usual-form__submit');
  const isLive = form.hasAttribute('action');

  form.addEventListener('submit', (event) => {
    status.textContent = '';
    if (isLive) {
      submitButton.querySelector('.btn__label').textContent = 'Placing order…';
      return;
    }
    event.preventDefault();

    simulateMemberSubmit(submitButton, 'Placing order…', () => {
      status.textContent = "Front-end demo only — there's no server behind this yet, so nothing has actually been ordered.";
    });
  });
})();

// ----- Messages: compose form -----
(() => {
  const form = document.getElementById('message-form');
  if (!form) return;

  const input = form.elements.message;
  const list = document.getElementById('message-list');
  const status = document.querySelector('.message-compose__status');
  const sendButton = form.querySelector('.message-compose__send');
  const isLive = form.hasAttribute('action');

  // Open the thread at the newest message.
  if (list) list.scrollTop = list.scrollHeight;

  form.addEventListener('submit', (event) => {
    if (!isLive) event.preventDefault();

    const text = input.value.trim();
    if (!text) { event.preventDefault(); input.focus(); return; }

    if (isLive) {
      sendButton.querySelector('.btn__label').textContent = 'Sending…';
      return;
    }

    simulateMemberSubmit(sendButton, 'Sending…', () => {
      const item = document.createElement('li');
      item.className = 'message message--member';
      item.innerHTML = `
        <span class="message__avatar" aria-hidden="true">AR</span>
        <div class="message__bubble">
          <p class="message__meta"><span class="message__author">You</span><span class="message__time">Just now</span></p>
          <p class="message__body"></p>
        </div>
      `;
      item.querySelector('.message__body').textContent = text;
      list.appendChild(item);
      list.scrollTop = list.scrollHeight;

      form.reset();
      status.textContent = "Front-end demo only — there's no server behind this yet, so this hasn't actually been sent to the café.";
    });
  });
})();

// ----- Usual order: highlight the selected drink option -----
(() => {
  const optionList = document.getElementById('drink-options');
  if (!optionList) return;

  const options = optionList.querySelectorAll('.option');

  optionList.addEventListener('change', () => {
    options.forEach((option) => {
      option.classList.toggle('is-selected', option.querySelector('input').checked);
    });
  });
})();

// ----- Usual order: save form -----
(() => {
  const form = document.getElementById('usual-form');
  if (!form) return;

  const summary = document.getElementById('usual-summary');
  const note = document.getElementById('usual-note');
  const status = form.querySelector('.usual-form__status');
  const submitButton = form.querySelector('.usual-form__submit');

  const isLive = form.hasAttribute('action');

  form.addEventListener('submit', (event) => {
    if (isLive) {
      submitButton.querySelector('.btn__label').textContent = 'Saving…';
      return;
    }
    event.preventDefault();

    const drink = form.elements.drink.value;
    const milk = form.elements.milk.value;
    const size = form.elements.size.value;
    const extraShot = form.elements['extra-shot'].checked;
    const addBake = form.elements['add-bake'].checked;
    const pickup = form.elements.pickup.value;

    const summaryParts = [drink, milk === 'None' ? null : `${milk} milk`, extraShot ? 'Extra shot' : null, size].filter(Boolean);
    const pickupPhrase = pickup === 'As soon as possible' ? 'as soon as possible' : `at ${pickup}`;
    const notePrefix = addBake ? 'Plus a Morning Bake, pickup' : 'Pickup';

    simulateMemberSubmit(submitButton, 'Saving…', () => {
      summary.textContent = summaryParts.join(' · ');
      note.textContent = `${notePrefix} ${pickupPhrase}.`;
      status.textContent = "Saved — front-end demo only, this isn't wired up to a server yet.";
    });
  });
})();
