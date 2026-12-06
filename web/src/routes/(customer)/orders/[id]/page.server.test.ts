import { describe, expect, it, vi } from 'vitest';
import { json } from '#lib/server/test-event.ts';
import { load } from './+page.server.ts';

vi.mock('#lib/server/runtime-config.ts', () => ({ config: () => ({ apiUrl: 'http://api.test' }) }));

function event(api: Response) {
	const fetch = vi.fn<(r: Request) => Promise<Response>>().mockResolvedValue(api);
	const headers: Record<string, string> = {};
	return {
		fetch,
		headers,
		event: {
			setHeaders: (h: Record<string, string>) => Object.assign(headers, h),
			url: new URL('https://bakery.test/orders/o-1?t=tok%20en'),
			params: { id: 'o-1' },
			locals: {},
			// openapi-fetch only ever calls fetch(Request), which is the one signature the mock implements.
			fetch: fetch as unknown as typeof globalThis.fetch
		}
	};
}
const run = (e: unknown) => (load as (e: unknown) => Promise<unknown>)(e);

describe('confirmation page', () => {
	it('asks the API for the order with the link’s token', async () => {
		const confirmation = { code: 'K7Q2', status: 'reserved' };
		const { event: e, fetch } = event(json(200, confirmation));

		await expect(run(e)).resolves.toEqual({ order: confirmation });
		expect(fetch.mock.calls[0]?.[0].url).toBe('http://api.test/api/orders/o-1/confirmation?t=tok%20en');
	});

	it('keeps the page, which shows the customer’s email, out of every cache', async () => {
		const { event: e, headers } = event(json(200, { code: 'K7Q2' }));

		await run(e);
		expect(headers['cache-control']).toBe('no-store');
	});

	it('shows not found for a wrong or old link', async () => {
		const { event: e } = event(json(404, { status: 404, code: 'ordering.not_found' }));

		await expect(run(e)).rejects.toMatchObject({ status: 404 });
	});
});
