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

type Api = Response | Error | ((request: Request) => Response | Error);

/**
 * A POST of `form` to `path` from a customer at 203.0.113.7. The API answers `api`: one response, an error it
 * throws (a dropped connection), or a function answering each request.
 */
export function postEvent(path: string, form: Record<string, string>, session: Session | undefined, api: Api) {
	const fetch = vi.fn<(r: Request) => Promise<Response>>();
	fetch.mockImplementation(async (request) => {
		const answer = typeof api === 'function' ? api(request) : api;
		if (answer instanceof Error) throw answer;
		return answer.clone();
	});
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
			params: {},
			getClientAddress: () => '203.0.113.7'
		}
	};
}

/** The request the action sent to the API (openapi-fetch passes one Request to fetch); the first, or the one to `path`. */
export function sent(fetch: { mock: { calls: [Request][] } }, path?: string): Request {
	const call = path ? fetch.mock.calls.find(([r]) => new URL(r.url).pathname === path) : fetch.mock.calls[0];
	if (!call) throw new Error(`the API was not called${path ? ` at ${path}` : ''}`);
	return call[0];
}
