// Calls to the staff inbox API (Controllers/CafeInboxController.cs in this project).
// umbHttpClient is the backoffice's own HTTP client: it already carries the
// signed-in user's credentials, so no token handling is needed here.
import { umbHttpClient } from '@umbraco-cms/backoffice/http-client';

const base = '/umbraco/cafe-inbox/api/v1';

async function call(promise) {
  const { data, error, response } = await promise;
  if (error || (response && !response.ok)) {
    throw new Error(typeof error === 'string' ? error : `Request failed (${response?.status ?? 'no response'})`);
  }
  return data;
}

const json = { 'Content-Type': 'application/json' };

export const cafeApi = {
  orders: (status) => call(umbHttpClient.get({ url: `${base}/orders`, query: status ? { status } : undefined })),
  setStatus: (id, status) => call(umbHttpClient.post({ url: `${base}/orders/${id}/status`, body: { status }, headers: json })),
  threads: () => call(umbHttpClient.get({ url: `${base}/threads` })),
  thread: (memberKey) => call(umbHttpClient.get({ url: `${base}/threads/${memberKey}` })),
  reply: (memberKey, body) => call(umbHttpClient.post({ url: `${base}/threads/${memberKey}/reply`, body: { body }, headers: json })),
};

// Stored times are UTC; staff read them in the café's time zone.
export function cafeTime(utc) {
  const date = new Date(utc.endsWith('Z') ? utc : `${utc}Z`);
  return date.toLocaleString('en-GB', {
    timeZone: 'Europe/London', weekday: 'short', day: 'numeric', month: 'short', hour: 'numeric', minute: '2-digit',
  });
}
