#!/usr/bin/env node
// A tiny mail catcher for the tests and for local development: nothing it
// receives is ever delivered.
//
// It accepts SMTP on port 2525 (override with --smtp-port) and keeps every
// message in memory. It serves the messages as JSON on
// http://localhost:37418/api/messages (override with --http-port), newest
// first, each as {id, from, to, replyTo, subject, date, body}.
// GET /api/messages/{id} returns one message and DELETE /api/messages clears
// them all. That's enough for scripted checks to find a password reset link or
// a contact form notification.
//
// It also serves a small inbox page on http://localhost:37418/: a list of
// messages on the left, the open message on the right. The page polls the
// API, so a new email appears within a second.
//
// Usage: node acceptance/mail-sink.js [--smtp-port 2525] [--http-port 37418] [--smtp-host 127.0.0.1]
//
// tools/start-site.sh points a site's SMTP settings at port 2525.
'use strict';
const http = require('http');
const net = require('net');

const MESSAGES = [];
let nextId = 1;

// ---- MIME parsing: just enough to read the headers and pick the body ----

/** Split a raw message (or MIME part) into its header lines and body bytes. */
function splitPart(raw) {
  let end = -1;
  let skip = 0;
  for (let i = 0; i < raw.length; i++) {
    if (raw[i] !== 0x0a) continue;
    if (raw[i + 1] === 0x0a) { end = i + 1; skip = 1; break; }
    if (raw[i + 1] === 0x0d && raw[i + 2] === 0x0a) { end = i + 1; skip = 2; break; }
  }
  if (raw.length && (raw[0] === 0x0a || (raw[0] === 0x0d && raw[1] === 0x0a))) {
    end = 0; skip = raw[0] === 0x0a ? 1 : 2;
  }
  const head = end === -1 ? raw : raw.subarray(0, end);
  const body = end === -1 ? Buffer.alloc(0) : raw.subarray(end + skip);
  const headers = [];
  for (const line of head.toString('latin1').split(/\r?\n/)) {
    if (/^[ \t]/.test(line) && headers.length) {
      headers[headers.length - 1][1] += line; // unfold: drop the line break, keep the whitespace
    } else {
      const colon = line.indexOf(':');
      if (colon > 0) headers.push([line.slice(0, colon).trim(), line.slice(colon + 1).replace(/^[ \t]+/, '')]);
    }
  }
  return { headers, body };
}

function decodeBytes(bytes, charset) {
  const label = (charset || 'us-ascii').trim().toLowerCase();
  if (label === 'us-ascii' || label === 'ascii') {
    return Array.from(bytes, (b) => (b < 0x80 ? String.fromCharCode(b) : '�')).join('');
  }
  try {
    return new TextDecoder(label).decode(bytes);
  } catch {
    return new TextDecoder('utf-8').decode(bytes);
  }
}

function decodeQ(text, underscores) {
  const src = underscores ? text.replace(/_/g, ' ') : text;
  const out = [];
  for (let i = 0; i < src.length; i++) {
    const hex = src.slice(i + 1, i + 3);
    if (src[i] === '=' && /^[0-9A-Fa-f]{2}$/.test(hex)) { out.push(parseInt(hex, 16)); i += 2; } else out.push(src.charCodeAt(i) & 0xff);
  }
  return Buffer.from(out);
}

/** A header value with its RFC 2047 encoded words decoded. Raw 8-bit bytes are read as UTF-8. */
function decodeHeader(value) {
  const text = Buffer.from(value, 'latin1').toString('utf8');
  return text
    .replace(/(=\?[^?\s]+\?[BbQq]\?[^?\s]*\?=)[ \t]+(?==\?[^?\s]+\?[BbQq]\?[^?\s]*\?=)/g, '$1')
    .replace(/=\?([^?\s]+)\?([BbQq])\?([^?\s]*)\?=/g, (whole, charset, enc, data) => {
      const bytes = enc.toUpperCase() === 'B' ? Buffer.from(data, 'base64') : decodeQ(data, true);
      return decodeBytes(bytes, charset.split('*')[0]);
    })
    .trim();
}

function header(part, name) {
  const h = part.headers.find(([k]) => k.toLowerCase() === name.toLowerCase());
  return h ? decodeHeader(h[1]) : null;
}

function headerAll(part, name) {
  return part.headers.filter(([k]) => k.toLowerCase() === name.toLowerCase()).map(([, v]) => decodeHeader(v));
}

/** {value, params} for a header like Content-Type: text/plain; charset="utf-8". */
function parseParams(value) {
  const [first, ...rest] = (value || '').split(';');
  const params = {};
  for (const p of rest) {
    const eq = p.indexOf('=');
    if (eq === -1) continue;
    params[p.slice(0, eq).trim().toLowerCase()] = p.slice(eq + 1).trim().replace(/^"(.*)"$/, '$1');
  }
  return { value: first.trim().toLowerCase(), params };
}

function contentType(part) {
  const ct = parseParams(header(part, 'Content-Type'));
  return /^[^/\s]+\/[^/\s]+$/.test(ct.value) ? ct : { value: 'text/plain', params: ct.params };
}

function subparts(part) {
  const boundary = contentType(part).params.boundary;
  if (!boundary) return [];
  const text = part.body.toString('latin1');
  const marker = `--${boundary}`;
  const out = [];
  let pos = text.indexOf(marker);
  while (pos !== -1) {
    let start = text.indexOf('\n', pos);
    if (start === -1 || text.startsWith(`${marker}--`, pos)) break;
    start += 1;
    let next = text.indexOf(`\n${marker}`, start);
    if (next === -1) next = text.length;
    let end = next;
    if (text[end - 1] === '\r') end -= 1;
    out.push(splitPart(Buffer.from(text.slice(start, end), 'latin1')));
    pos = next === text.length ? -1 : next + 1;
  }
  return out;
}

function isAttachment(part) {
  return parseParams(header(part, 'Content-Disposition')).value === 'attachment';
}

/** The candidate body parts as [priority, part], walked the way Python's email get_body() walks them. */
function* findBody(part, prefs) {
  if (isAttachment(part)) return;
  const [main, sub] = contentType(part).value.split('/');
  if (main === 'text') {
    if (prefs.includes(sub)) yield [prefs.indexOf(sub), part];
    return;
  }
  if (main !== 'multipart') return;
  const parts = subparts(part);
  if (sub !== 'related') {
    for (const p of parts) yield* findBody(p, prefs);
    return;
  }
  const start = contentType(part).params.start;
  const candidate = (start && parts.find((p) => header(p, 'Content-ID') === start)) || parts[0];
  if (candidate) yield* findBody(candidate, prefs);
}

function getBody(msg, prefs) {
  let best = prefs.length;
  let body = null;
  for (const [prio, part] of findBody(msg, prefs)) {
    if (prio < best) { best = prio; body = part; if (prio === 0) break; }
  }
  return body;
}

function textContent(part) {
  const cte = (header(part, 'Content-Transfer-Encoding') || '').trim().toLowerCase();
  let bytes = part.body;
  if (cte === 'base64') bytes = Buffer.from(bytes.toString('latin1').replace(/[^A-Za-z0-9+/=]/g, ''), 'base64');
  else if (cte === 'quoted-printable') bytes = decodeQ(bytes.toString('latin1').replace(/=\r?\n/g, ''), false);
  return decodeBytes(bytes, contentType(part).params.charset);
}

function store(raw, mailFrom, rcptTo) {
  const msg = splitPart(raw);
  const part = getBody(msg, ['plain', 'html']);
  const htmlPart = getBody(msg, ['html']);
  const to = headerAll(msg, 'To');
  MESSAGES.unshift({
    id: nextId++,
    from: header(msg, 'From') ?? mailFrom,
    to: to.length ? to : rcptTo,
    replyTo: header(msg, 'Reply-To'),
    subject: header(msg, 'Subject') ?? '',
    date: header(msg, 'Date'),
    body: part ? textContent(part) : '',
    html: htmlPart ? textContent(htmlPart) : null,
  });
}

// ---- SMTP ----

/** Strip any of the characters in `chars` from both ends of `s`, like Python's str.strip(chars). */
function stripChars(s, chars) {
  let a = 0;
  let b = s.length;
  while (a < b && chars.includes(s[a])) a++;
  while (b > a && chars.includes(s[b - 1])) b--;
  return s.slice(a, b);
}

function smtpSession(socket) {
  // Only this machine may send (the listener can be on all interfaces: see the header).
  if (!/^(127\.|::1$|::ffff:127\.)/.test(socket.remoteAddress || '')) { socket.destroy(); return; }
  const send = (line) => { if (!socket.destroyed) socket.write(`${line}\r\n`); };
  let buffer = Buffer.alloc(0);
  let mailFrom = '';
  let rcptTo = [];
  let data = null; // the message being received, while in DATA mode
  let closed = false;

  function handle(line) {
    if (data) {
      const s = line.toString('latin1');
      if (s === '.\r\n' || s === '.\n') {
        store(Buffer.concat(data), mailFrom, rcptTo);
        data = null;
        send('250 OK: queued');
      } else {
        data.push(line.subarray(0, 2).toString('latin1') === '..' ? line.subarray(1) : line);
      }
      return;
    }
    const cmd = line.toString('utf8').trim();
    const upper = cmd.toUpperCase();
    if (upper.startsWith('EHLO') || upper.startsWith('HELO')) {
      send('250-mail-sink');
      send('250 8BITMIME');
    } else if (upper.startsWith('MAIL FROM')) {
      mailFrom = stripChars(cmd.slice(10), ' <>');
      rcptTo = [];
      send('250 OK');
    } else if (upper.startsWith('RCPT TO')) {
      rcptTo.push(stripChars(cmd.slice(8), ' <>'));
      send('250 OK');
    } else if (upper === 'DATA') {
      send('354 End data with <CR><LF>.<CR><LF>');
      data = [];
    } else if (upper === 'QUIT') {
      send('221 Bye');
      closed = true;
      socket.end();
    } else if (upper === 'RSET' || upper === 'NOOP') {
      send('250 OK');
    } else {
      send('502 Command not implemented');
    }
  }

  socket.on('data', (chunk) => {
    buffer = Buffer.concat([buffer, chunk]);
    let nl;
    while (!closed && (nl = buffer.indexOf(0x0a)) !== -1) {
      const line = buffer.subarray(0, nl + 1);
      buffer = buffer.subarray(nl + 1);
      handle(line);
    }
  });
  socket.on('end', () => {
    if (closed) return;
    if (buffer.length) handle(buffer); // a last line with no line break
    if (data) store(Buffer.concat(data), mailFrom, rcptTo); // connection dropped mid-DATA
    socket.end();
  });
  socket.on('error', () => {});
  send('220 mail-sink ready');
}

// ---- The inbox page (Papercut's stand-in on camera) ----

const INBOX_PAGE = String.raw`<!DOCTYPE html>
<html lang="en-GB">
<head>
<meta charset="utf-8">
<title>Papercut</title>
<meta name="viewport" content="width=device-width, initial-scale=1">
<style>
  :root { --bar: #2b3a4a; --line: #dde3ea; --muted: #6b7785; --pick: #e6f0fb; --pickline: #2f7bd8; }
  * { box-sizing: border-box; }
  html, body { margin: 0; height: 100%; font: 14px/1.45 "Segoe UI", system-ui, -apple-system, sans-serif; color: #1d2731; background: #fff; }
  .app { display: grid; grid-template-rows: 44px 1fr; height: 100%; }
  header { background: var(--bar); color: #fff; display: flex; align-items: center; gap: 12px; padding: 0 16px; }
  .mark { width: 22px; height: 22px; border-radius: 4px; background: #fff; position: relative; transform: rotate(-6deg); box-shadow: 2px 2px 0 rgba(0,0,0,.25); }
  .mark::after { content: ""; position: absolute; left: 4px; right: 4px; top: 7px; height: 2px; background: var(--bar); box-shadow: 0 4px 0 var(--bar), 0 8px 0 var(--bar); }
  header h1 { font-size: 16px; font-weight: 600; margin: 0; letter-spacing: .2px; }
  header .count { margin-left: auto; font-size: 13px; opacity: .8; }
  header .tag { font-size: 11px; padding: 2px 8px; border-radius: 10px; background: rgba(255,255,255,.14); opacity: .85; }
  main { display: grid; grid-template-columns: minmax(300px, 34%) 1fr; min-height: 0; }
  .list { border-right: 1px solid var(--line); overflow: auto; background: #fafbfc; }
  .row { display: block; padding: 10px 14px; border-bottom: 1px solid var(--line); border-left: 3px solid transparent; color: inherit; text-decoration: none; }
  .row:hover { background: #f1f4f7; }
  .row.on { background: var(--pick); border-left-color: var(--pickline); }
  .row .top { display: flex; gap: 8px; font-size: 13px; color: var(--muted); }
  .row .top .when { margin-left: auto; white-space: nowrap; }
  .row .subj { font-weight: 600; margin-top: 2px; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
  .row .to { font-size: 13px; color: var(--muted); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
  .empty { padding: 40px 20px; text-align: center; color: var(--muted); }
  .view { overflow: auto; min-width: 0; }
  .head { padding: 18px 24px 14px; border-bottom: 1px solid var(--line); }
  .head h2 { margin: 0 0 10px; font-size: 20px; font-weight: 600; }
  .head dl { display: grid; grid-template-columns: 80px 1fr; gap: 3px 12px; margin: 0; font-size: 14px; }
  .head dt { color: var(--muted); }
  .head dd { margin: 0; word-break: break-all; }
  .tabs { display: flex; gap: 2px; padding: 0 24px; border-bottom: 1px solid var(--line); }
  .tabs span { padding: 8px 12px; font-size: 13px; color: var(--muted); border-bottom: 2px solid transparent; }
  .tabs span.on { color: #1d2731; border-bottom-color: var(--pickline); }
  .body { padding: 20px 24px; }
  .body pre a { color: #1a5fb4; }
  .body pre { margin: 0; font: 15px/1.55 "Segoe UI", system-ui, -apple-system, sans-serif; white-space: pre-wrap; word-break: break-word; }
  .body iframe { width: 100%; min-height: 60vh; border: 0; }
</style>
</head>
<body>
<div class="app">
  <header><span class="mark" aria-hidden="true"></span><h1>Papercut</h1><span class="tag">illustration</span><span class="count" id="count"></span></header>
  <main>
    <nav class="list" id="list" aria-label="Messages"></nav>
    <section class="view" id="view" aria-live="polite"></section>
  </main>
</div>
<script>
const list = document.getElementById('list');
const view = document.getElementById('view');
const count = document.getElementById('count');
let messages = [];
let picked = null;
let lastNewest = null;
const fromPath = () => { const m = location.pathname.match(/^\/messages\/(\d+)$/); return m ? Number(m[1]) : null; };
const esc = (t) => String(t ?? '').replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
// Plain text: web addresses become links that open in a new tab, as Papercut draws them.
const linkify = (t) => esc(t).replace(/https?:\/\/[^\s<]+/g, (u) => '<a href="' + u + '" target="_blank" rel="noopener">' + u + '</a>');
const many = (v) => (Array.isArray(v) ? v.join(', ') : v || '');
const when = (d) => { const t = d ? new Date(d) : null; return t && !isNaN(t) ? t.toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit' }) : ''; };
const full = (d) => { const t = d ? new Date(d) : null; return t && !isNaN(t) ? t.toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'medium' }) : esc(d); };
function drawList() {
  count.textContent = messages.length === 1 ? '1 message' : messages.length + ' messages';
  if (!messages.length) { list.innerHTML = '<div class="empty">No messages yet</div>'; return; }
  list.innerHTML = messages.map((m) => '<a class="row' + (m.id === picked ? ' on' : '') + '" href="/messages/' + m.id + '" data-id="' + m.id + '">' +
    '<div class="top"><span>' + esc(m.from) + '</span><span class="when">' + when(m.date) + '</span></div>' +
    '<div class="subj">' + esc(m.subject || '(no subject)') + '</div>' +
    '<div class="to">To: ' + esc(many(m.to)) + '</div></a>').join('');
}
function drawView() {
  const m = messages.find((x) => x.id === picked);
  if (!m) { view.innerHTML = '<div class="empty">' + (messages.length ? 'Select a message to read it' : 'Waiting for email on port 25') + '</div>'; return; }
  const rows = [['From', m.from], ['To', many(m.to)]];
  if (m.replyTo) rows.push(['Reply-To', m.replyTo]);
  rows.push(['Date', null]);
  view.innerHTML = '<div class="head"><h2>' + esc(m.subject || '(no subject)') + '</h2><dl>' +
    rows.map(([k, v]) => '<dt>' + k + '</dt><dd>' + (k === 'Date' ? full(m.date) : esc(v)) + '</dd>').join('') + '</dl></div>' +
    '<div class="tabs"><span class="on">' + (m.html ? 'HTML' : 'Message') + '</span></div>' +
    '<div class="body">' + (m.html ? '<iframe sandbox title="Message body"></iframe>' : '<pre>' + linkify(m.body) + '</pre>') + '</div>';
  if (m.html) { const f = view.querySelector('iframe'); f.srcdoc = m.html; f.onload = () => { try { f.style.height = f.contentDocument.documentElement.scrollHeight + 'px'; } catch (e) {} }; }
}
list.addEventListener('click', (e) => {
  const a = e.target.closest('a.row'); if (!a) return;
  e.preventDefault(); picked = Number(a.dataset.id); history.pushState(null, '', '/messages/' + picked); drawList(); drawView();
});
addEventListener('popstate', () => { picked = fromPath(); drawList(); drawView(); });
async function poll() {
  try {
    const r = await fetch('/api/messages', { cache: 'no-store' });
    const next = await r.json();
    const sig = JSON.stringify(next.map((m) => m.id));
    if (sig !== JSON.stringify(messages.map((m) => m.id))) {
      const newest = next.length ? next[0].id : null;
      // A new email opens on arrival, as a mail catcher does.
      if (lastNewest !== null && newest !== null && newest !== lastNewest) picked = newest;
      lastNewest = newest;
      messages = next;
      if (picked !== null && !messages.some((m) => m.id === picked)) picked = null;
      drawList(); drawView();
    }
  } catch (e) {}
  setTimeout(poll, 700);
}
picked = fromPath();
drawList(); drawView();
fetch('/api/messages', { cache: 'no-store' }).then((r) => r.json()).then((m) => { messages = m; lastNewest = m.length ? m[0].id : 0; drawList(); drawView(); poll(); }).catch(() => poll());
</script>
</body>
</html>
`;

// ---- HTTP API ----

function api(req, res) {
  const json = (status, payload) => {
    const body = Buffer.from(JSON.stringify(payload));
    res.writeHead(status, { 'Content-Type': 'application/json', 'Content-Length': body.length });
    res.end(body);
  };
  if (req.method === 'GET') {
    const p = req.url.replace(/\/+$/, '');
    const parts = p.split('/');
    if (p === '' || p === '/' || /^\/messages\/\d+$/.test(p)) {
      const page = Buffer.from(INBOX_PAGE);
      res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8', 'Content-Length': page.length });
      return res.end(page);
    }
    if (p === '/api/messages') return json(200, MESSAGES);
    if (parts.length === 4 && parts[1] === 'api' && parts[2] === 'messages') {
      const found = MESSAGES.find((m) => String(m.id) === parts[3]);
      return found ? json(200, found) : json(404, {});
    }
    return json(404, {});
  }
  if (req.method === 'DELETE') {
    MESSAGES.length = 0;
    return json(200, {});
  }
  return json(501, { error: `Unsupported method ${req.method}` });
}

function port(args, name, fallback) {
  const i = args.indexOf(name);
  const eq = args.find((a) => a.startsWith(`${name}=`));
  const value = eq ? eq.slice(name.length + 1) : i === -1 ? undefined : args[i + 1];
  if (value === undefined) return fallback;
  const n = Number(value);
  if (!Number.isInteger(n) || n < 0 || n > 65535) {
    console.error(`mail-sink: ${name} needs a port number, got '${value}'`);
    process.exit(2);
  }
  return n;
}

function main() {
  const args = process.argv.slice(2);
  const smtpPort = port(args, '--smtp-port', 2525);
  const httpPort = port(args, '--http-port', 37418);
  const at = args.indexOf('--smtp-host');
  const smtpHost = at >= 0 ? args[at + 1] : '127.0.0.1';
  const fail = (what) => (e) => {
    console.error(`mail-sink: can't listen for ${what}: ${e.message}`);
    process.exit(1);
  };
  http.createServer(api).on('error', fail('HTTP')).listen(httpPort, '127.0.0.1', () => {
    net.createServer(smtpSession).on('error', fail('SMTP')).listen(smtpPort, smtpHost, () => {
      console.log(`mail-sink: SMTP on localhost:${smtpPort}, messages on http://localhost:${httpPort}/api/messages, inbox on http://localhost:${httpPort}/`);
    });
  });
}

if (require.main === module) main();

module.exports = { splitPart, getBody, textContent, decodeHeader };
