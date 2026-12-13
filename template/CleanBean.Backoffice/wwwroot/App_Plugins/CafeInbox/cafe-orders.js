// The Café section's Orders dashboard: every order, newest first, with a
// button that moves each one to its next status (Received → Ready → Collected).
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { html, css, nothing } from '@umbraco-cms/backoffice/external/lit';
import { UMB_NOTIFICATION_CONTEXT } from '@umbraco-cms/backoffice/notification';
import { cafeApi, cafeTime } from './cafe-api.js';

const NEXT = { Received: 'Ready', Ready: 'Collected' };
const ACTION = { Received: 'Mark order ready', Ready: 'Mark collected' };
const FILTERS = [['', 'All'], ['Received', 'Received'], ['Ready', 'Ready'], ['Collected', 'Collected']];

export class CafeInboxOrders extends UmbLitElement {
  static properties = {
    _orders: { state: true },
    _filter: { state: true },
    _error: { state: true },
    _busy: { state: true },
  };

  constructor() {
    super();
    this._orders = undefined;
    this._filter = 'Received';
    this._error = '';
    this._busy = 0;
    this.consumeContext(UMB_NOTIFICATION_CONTEXT, (context) => { this._notifications = context; });
  }

  connectedCallback() {
    super.connectedCallback();
    this.#load();
  }

  async #load() {
    this._error = '';
    try {
      this._orders = await cafeApi.orders(this._filter || undefined);
    } catch (e) {
      this._error = e.message;
    }
  }

  #setFilter(value) {
    this._filter = value;
    this._orders = undefined;
    this.#load();
  }

  async #advance(order) {
    const next = NEXT[order.status];
    if (!next) return;
    this._busy = order.id;
    try {
      await cafeApi.setStatus(order.id, next);
      this._notifications?.peek('positive', { data: { headline: `Order #${order.id} is ${next.toLowerCase()}`, message: `${order.memberName}: ${order.size} ${order.drinkName}` } });
      await this.#load();
    } catch (e) {
      this._notifications?.peek('danger', { data: { headline: 'Couldn’t update the order', message: e.message } });
      // Someone else may have moved it on already (the API answers 409): show the current state.
      await this.#load();
    } finally {
      this._busy = 0;
    }
  }

  #details(order) {
    const extras = [order.milk && order.milk !== 'None' ? `${order.milk} milk` : (order.milk === 'None' ? 'no milk' : ''), order.extraShot ? 'extra shot' : '', order.addBake ? 'plus the morning bake' : '']
      .filter(Boolean).join(', ');
    return extras;
  }

  render() {
    return html`
      <uui-box headline="Orders">
        <div slot="header-actions" class="filters" role="group" aria-label="Show orders">
          ${FILTERS.map(([value, label]) => html`
            <uui-button compact look=${this._filter === value ? 'primary' : 'secondary'} label=${label}
              @click=${() => this.#setFilter(value)}>${label}</uui-button>`)}
          <uui-button compact look="outline" label="Refresh" @click=${() => this.#load()}>
            <uui-icon name="icon-refresh"></uui-icon> Refresh
          </uui-button>
        </div>
        ${this._error ? html`<p class="error">${this._error}</p>` : nothing}
        ${this._orders === undefined ? html`<uui-loader></uui-loader>` : this.#renderTable()}
      </uui-box>
    `;
  }

  #renderTable() {
    if (this._orders.length === 0) {
      return html`<p class="empty">No ${this._filter ? this._filter.toLowerCase() + ' ' : ''}orders right now.</p>`;
    }
    return html`
      <uui-table aria-label="Orders">
        <uui-table-head>
          <uui-table-head-cell>Order</uui-table-head-cell>
          <uui-table-head-cell>Member</uui-table-head-cell>
          <uui-table-head-cell>Drink</uui-table-head-cell>
          <uui-table-head-cell>Pickup</uui-table-head-cell>
          <uui-table-head-cell>Status</uui-table-head-cell>
          <uui-table-head-cell></uui-table-head-cell>
        </uui-table-head>
        ${this._orders.map((order) => html`
          <uui-table-row>
            <uui-table-cell>#${order.id}<br><small>${cafeTime(order.createdUtc)}</small></uui-table-cell>
            <uui-table-cell>${order.memberName}<br><small>${order.memberEmail}</small></uui-table-cell>
            <uui-table-cell>
              <strong>${order.size} ${order.drinkName}</strong>
              ${this.#details(order) ? html`<br><small>${this.#details(order)}</small>` : nothing}
              ${order.notes ? html`<br><small>Note: ${order.notes}</small>` : nothing}
            </uui-table-cell>
            <uui-table-cell>${order.pickup}</uui-table-cell>
            <uui-table-cell><uui-tag look=${order.status === 'Ready' ? 'primary' : 'secondary'} color=${order.status === 'Ready' ? 'positive' : 'default'}>${order.status}</uui-tag></uui-table-cell>
            <uui-table-cell>
              ${NEXT[order.status] ? html`
                <uui-button look="primary" label=${ACTION[order.status]} .state=${this._busy === order.id ? 'waiting' : undefined}
                  @click=${() => this.#advance(order)}>${ACTION[order.status]}</uui-button>` : nothing}
            </uui-table-cell>
          </uui-table-row>`)}
      </uui-table>
    `;
  }

  static styles = css`
    :host { display: block; padding: var(--uui-size-layout-1); }
    .filters { display: flex; gap: var(--uui-size-space-2); flex-wrap: wrap; }
    small { color: var(--uui-color-text-alt); }
    .empty { margin: 0; }
    .error { color: var(--uui-color-danger); }
  `;
}

customElements.define('cafe-inbox-orders', CafeInboxOrders);
export default CafeInboxOrders;
