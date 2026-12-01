// Hjælpere til kald fra JavaScript til actions i web (web/.claude/CLAUDE.md, JSON-actions).
// GET svarer med JSON. POST/PUT/DELETE sender anti-forgery-tokenet i headeren RequestVerificationToken fra <meta> i layoutet.

export function requestToken() {
  return document.querySelector('meta[name="request-verification-token"]')?.content ?? '';
}

export async function getJson(url) {
  const response = await fetch(url, { headers: { Accept: 'application/json' }, cache: 'no-store', credentials: 'same-origin' });
  if (!response.ok || !response.headers.get('content-type')?.includes('application/json')) {
    throw new Error(`GET ${url} gav ${response.status}`);
  }
  return response.json();
}

export async function sendJson(url, method, body) {
  const response = await fetch(url, {
    method,
    credentials: 'same-origin',
    headers: { 'Content-Type': 'application/json', Accept: 'application/json', RequestVerificationToken: requestToken() },
    body: body === undefined ? undefined : JSON.stringify(body)
  });
  const isJson = response.headers.get('content-type')?.includes('application/json');
  return { ok: response.ok, status: response.status, data: isJson ? await response.json() : null };
}

export const postJson = (url, body) => sendJson(url, 'POST', body);
