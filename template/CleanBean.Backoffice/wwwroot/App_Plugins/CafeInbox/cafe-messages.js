// The Café section's Messages dashboard: one row per member who has written
// in (unread count first), and the open thread with a reply box. A reply
// shows on the member's Messages page the next time they load it.
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { html, css, nothing } from '@umbraco-cms/backoffice/external/lit';
import { UMB_NOTIFICATION_CONTEXT } from '@umbraco-cms/backoffice/notification';
import { cafeApi, cafeTime } from './cafe-api.js';

export class CafeInboxMessages extends UmbLitElement {
  static properties = {
    _threads: { state: true },
    _open: { state: true },
    _messages: { state: true },
    _reply: { state: true },
    _sending: { state: true },
    _error: { state: true },
  };

  constructor() {
    super();
    this._threads = undefined;
    this._open = null;
    this._messages = [];
    this._reply = '';
    this._sending = false;
    this._error = '';
    this.consumeContext(UMB_NOTIFICATION_CONTEXT, (context) => { this._notifications = context; });
  }

  connectedCallback() {
    super.connectedCallback();
    this.#loadThreads();
  }

  async #loadThreads() {
    this._error = '';
    try {
      this._threads = await cafeApi.threads();
    } catch (e) {
      this._error = e.message;
    }
  }

  async #openThread(thread) {
    this._open = thread;
    this._messages = undefined;
    this._reply = '';
    try {
      this._messages = await cafeApi.thread(thread.memberKey);
      // Opening the thread marked it read; refresh the unread counts.
      this.#loadThreads();
    } catch (e) {
      this._error = e.message;
    }
  }

  async #sendReply(event) {
    event.preventDefault();
    const body = this._reply.trim();
    if (!body || !this._open) return;
    this._sending = true;
    try {
      const reply = await cafeApi.reply(this._open.memberKey, body);
      this._messages = [...this._messages, reply];
      this._reply = '';
      this._notifications?.peek('positive', { data: { headline: 'Reply sent', message: `${this._open.memberName} will see it on their Messages page.` } });
      this.#loadThreads();
    } catch (e) {
      this._notifications?.peek('danger', { data: { headline: 'Couldn’t send the reply', message: e.message } });
    } finally {
      this._sending = false;
    }
  }

  render() {
    return html`
      <div class="layout">
        <uui-box headline="Conversations">
          <uui-button slot="header-actions" compact look="outline" label="Refresh" @click=${() => this.#loadThreads()}>
            <uui-icon name="icon-refresh"></uui-icon> Refresh
          </uui-button>
          ${this._error ? html`<p class="error">${this._error}</p>` : nothing}
          ${this._threads === undefined ? html`<uui-loader></uui-loader>` : this.#renderThreads()}
        </uui-box>
        <uui-box headline=${this._open ? this._open.memberName : 'Thread'}>
          ${this._open ? this.#renderThread() : html`<p class="empty">Choose a conversation to read it and reply.</p>`}
        </uui-box>
      </div>
    `;
  }

  #renderThreads() {
    if (this._threads.length === 0) return html`<p class="empty">No messages from members yet.</p>`;
    return html`
      <uui-ref-list>
        ${this._threads.map((thread) => html`
          <uui-ref-node name=${thread.memberName} detail=${`${thread.lastFromStaff ? 'You: ' : ''}${thread.lastBody}`}
            ?selected=${this._open?.memberKey === thread.memberKey} selectable
            @open=${() => this.#openThread(thread)} @selected=${() => this.#openThread(thread)}>
            <uui-icon slot="icon" name="icon-message"></uui-icon>
            ${thread.unread > 0 ? html`<uui-tag slot="tag" color="danger">${thread.unread} unread</uui-tag>` : nothing}
            <span slot="tag" class="when">${cafeTime(thread.lastUtc)}</span>
          </uui-ref-node>`)}
      </uui-ref-list>
    `;
  }

  #renderThread() {
    if (this._messages === undefined) return html`<uui-loader></uui-loader>`;
    return html`
      <p class="member-email">${this._open.memberEmail}</p>
      <ol class="thread">
        ${this._messages.map((message) => html`
          <li class=${message.fromStaff ? 'staff' : 'member'}>
            <p class="meta"><strong>${message.author}</strong> · ${cafeTime(message.createdUtc)}</p>
            <p class="body">${message.body}</p>
          </li>`)}
      </ol>
      <form @submit=${this.#sendReply}>
        <uui-label for="reply">Reply to ${this._open.memberName}</uui-label>
        <uui-textarea id="reply" label="Reply" maxlength="2000" .value=${this._reply}
          @input=${(e) => { this._reply = e.target.value; }}></uui-textarea>
        <uui-button type="submit" look="primary" label="Send reply" .state=${this._sending ? 'waiting' : undefined}
          ?disabled=${!this._reply.trim()}>Send reply</uui-button>
      </form>
    `;
  }

  static styles = css`
    :host { display: block; padding: var(--uui-size-layout-1); }
    .layout { display: grid; grid-template-columns: minmax(260px, 1fr) 2fr; gap: var(--uui-size-layout-1); align-items: start; }
    @media (max-width: 900px) { .layout { grid-template-columns: 1fr; } }
    .when { color: var(--uui-color-text-alt); font-size: var(--uui-type-small-size); }
    .empty, .member-email { margin: 0 0 var(--uui-size-space-4); color: var(--uui-color-text-alt); }
    .error { color: var(--uui-color-danger); }
    .thread { list-style: none; margin: 0 0 var(--uui-size-space-5); padding: 0; display: flex; flex-direction: column; gap: var(--uui-size-space-3); max-height: 420px; overflow-y: auto; }
    .thread li { padding: var(--uui-size-space-3) var(--uui-size-space-4); border-radius: var(--uui-border-radius); max-width: 80%; }
    .thread .member { background: var(--uui-color-surface-alt); align-self: flex-start; }
    .thread .staff { background: var(--uui-color-selected); color: var(--uui-color-selected-contrast); align-self: flex-end; }
    .meta { margin: 0 0 4px; font-size: var(--uui-type-small-size); }
    .body { margin: 0; white-space: pre-wrap; }
    form { display: flex; flex-direction: column; gap: var(--uui-size-space-3); align-items: flex-start; }
    uui-textarea { width: 100%; }
  `;
}

customElements.define('cafe-inbox-messages', CafeInboxMessages);
export default CafeInboxMessages;
