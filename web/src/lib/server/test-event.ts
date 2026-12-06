// Test support for form actions and loads: a request event with a stubbed API (fetch) and a session.
import { vi } from 'vitest';
import type { Session } from './auth.ts';

export const owner = (permissions: string[]): Session => ({
	id: 's1',
	subject: 'owner-1',
	client: 'admin',
	permissions,
	accessToken: 'token',
	accessExpiresAt: new Date('2026-12-01T10:05:00Z'),
	sessionExpiresAt: new Date('2026-12-01T18:00:00Z')
});

export const json = (status: number, body: unknown) =>
	new Response(JSON.stringify(body), { status, headers: { 'content-type': 'application/json' } });

/** A POST of `form` to `path`; the API answers `api` (or throws it, for a dropped connection). */
export function postEvent(path: string, form: Record<string, string>, session: Session, api: Response | Error) {
	const fetch = vi.fn<(r: Request) => Promise<Response>>();
	if (api instanceof Error) fetch.mockRejectedValue(api);
	else fetch.mockResolvedValue(api);
	const body = new FormData();
	for (const [k, v] of Object.entries(form)) body.set(k, v);
	return {
		fetch,
		event: {
			url: new URL(`https://bakery.test${path}`),
			request: new Request(`https://bakery.test${path}`, { method: 'POST', body }),
			// openapi-fetch only ever calls fetch(Request), which is the one signature the mock implements.
			fetch: fetch as unknown as typeof globalThis.fetch,
			locals: { session },
			params: {}
		}
	};
}

/** The request the action sent to the API (openapi-fetch passes one Request to fetch). */
export function sent(fetch: { mock: { calls: [Request][] } }): Request {
	const call = fetch.mock.calls[0];
	if (!call) throw new Error('the API was not called');
	return call[0];
}
