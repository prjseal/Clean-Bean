// The hook the Umbraco site calls when content changes (NextJsRevalidateService
// in CleanBean.Headless). It sends a POST with a small JSON body and signs the
// exact bytes of that body with HMAC SHA-256, in the x-hub-signature-256 header
// as "sha256=<lower case hex>".
import { createHmac, timingSafeEqual } from 'node:crypto';
import { revalidatePath, revalidateTag } from 'next/cache';
import { CACHE_TAGS } from '@/lib/umbraco';

export const dynamic = 'force-dynamic';

// Stale answers are never served after a message: the next visit waits for Umbraco.
const NOW = { expire: 0 };

function signatureIsValid(rawBody, header, secret) {
  const expected = Buffer.from('sha256=' + createHmac('sha256', secret).update(rawBody).digest('hex'));
  const given = Buffer.from(header ?? '');
  return given.length === expected.length && timingSafeEqual(given, expected);
}

export async function POST(request) {
  const secret = process.env.NEXTJS_REVALIDATE_WEBHOOK_SECRET;
  if (!secret) {
    return Response.json(
      { revalidated: false, message: 'NEXTJS_REVALIDATE_WEBHOOK_SECRET is not set.' },
      { status: 503 },
    );
  }

  const rawBody = Buffer.from(await request.arrayBuffer());
  if (!signatureIsValid(rawBody, request.headers.get('x-hub-signature-256'), secret)) {
    return Response.json({ revalidated: false, message: 'The signature is missing or wrong.' }, { status: 401 });
  }

  let payload;
  try {
    payload = JSON.parse(rawBody.toString('utf8'));
  } catch {
    payload = null;
  }
  if (!payload || typeof payload !== 'object' || Array.isArray(payload)) {
    return Response.json({ revalidated: false, message: 'The body is not a JSON object.' }, { status: 400 });
  }

  const tags = new Set();
  const paths = new Set();

  // A menu item or the Menu page was published.
  if (payload.updateMenu === true) {
    tags.add(CACHE_TAGS.menu);
  }

  // A dictionary item was saved. The labels are in the layout, so every page changes.
  if (payload.updateLocalisation === true) {
    tags.add(CACHE_TAGS.dictionary);
  }

  // Home, one of its children or Site Settings was published.
  if (payload.updateNavigation === true) {
    paths.add('/');
  }

  // One page was published. Its Umbraco path is refreshed here too, which
  // matters for /menu/ and is harmless for pages this site does not have.
  if (typeof payload.contentPath === 'string' && payload.contentPath.startsWith('/')) {
    paths.add(payload.contentPath.length > 1 ? payload.contentPath.replace(/\/+$/, '') : '/');
  }

  // The message does not say what went away, so throw everything out.
  if (payload.isUnpublished === true || payload.isDeleted === true || payload.isTrashed === true) {
    tags.add(CACHE_TAGS.menu);
    tags.add(CACHE_TAGS.dictionary);
    paths.add('/');
  }

  for (const tag of tags) {
    revalidateTag(tag, NOW);
  }
  for (const path of paths) {
    // "/" with "layout" covers every page under the root layout.
    if (path === '/') {
      revalidatePath('/', 'layout');
    } else {
      revalidatePath(path);
    }
  }

  return Response.json({ revalidated: true, tags: [...tags], paths: [...paths] });
}
