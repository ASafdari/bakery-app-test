import { describe, expect, it, vi } from 'vitest';
import type { Session } from './auth.ts';
import { apiFieldErrors, priceInput, saveBread, valuesFrom } from './bread.ts';

vi.mock('./runtime-config.ts', () => ({ config: () => ({ apiUrl: 'http://api.test' }) }));

describe('priceInput', () => {
	it.each([
		[480, '4.80'],
		[1205, '12.05'],
		[5, '0.05']
	])('shows %i cents in the edit form as %s', (cents, text) => {
		expect(priceInput(cents)).toBe(text);
	});
});

describe('valuesFrom', () => {
	it('keeps what the owner typed so a rejected form comes back filled in', () => {
		const data = new FormData();
		data.set('name', 'Rye');
		data.set('price', '4,8O');
		data.set('maxPerOrder', '6');
		expect(valuesFrom(data)).toEqual({ name: 'Rye', description: '', price: '4,8O', maxPerOrder: '6', onSale: false });
	});
});

describe('apiFieldErrors', () => {
	it('takes the first message per field from the API problem details', () => {
		expect(
			apiFieldErrors({
				errors: { price: ['Enter a price above 0.', 'other'], maxPerOrder: ['Enter a number from 1 to 999.'] }
			})
		).toEqual({ price: 'Enter a price above 0.', maxPerOrder: 'Enter a number from 1 to 999.' });
	});

	it('ignores fields the form does not have', () => {
		expect(apiFieldErrors({ errors: { somethingElse: ['x'] } })).toEqual({});
	});

	it('returns nothing for a problem without field errors', () => {
		expect(apiFieldErrors(undefined)).toEqual({});
	});
});

describe('saveBread', () => {
	const owner = (permissions = ['admin.catalog']): Session => ({
		id: 's1',
		subject: 'owner-1',
		client: 'admin',
		permissions,
		accessToken: 'token',
		accessExpiresAt: new Date('2026-12-01T10:05:00Z'),
		sessionExpiresAt: new Date('2026-12-01T18:00:00Z')
	});
	const product = { id: 'p1', name: 'Rye', description: null, priceCents: 480, maxPerOrder: 6, onSale: true };
	const json = (status: number, body: unknown) =>
		new Response(JSON.stringify(body), { status, headers: { 'content-type': 'application/json' } });
	// The request the action sent to the API (openapi-fetch passes one Request to fetch).
	const sent = (fetch: { mock: { calls: [Request][] } }) => {
		const call = fetch.mock.calls[0];
		if (!call) throw new Error('the API was not called');
		return call[0];
	};
	const goodForm = { name: 'Rye', description: '', price: '4,80', maxPerOrder: '6', onSale: 'on' };

	function event(api: Response, opts: { form?: Record<string, string>; session?: Session; path?: string } = {}) {
		const fetch = vi.fn<(r: Request) => Promise<Response>>().mockResolvedValue(api);
		const body = new FormData();
		for (const [k, v] of Object.entries(opts.form ?? goodForm)) body.set(k, v);
		const path = opts.path ?? '/admin/bread/new';
		return {
			fetch,
			event: {
				url: new URL(`https://bakery.test${path}`),
				request: new Request(`https://bakery.test${path}`, { method: 'POST', body }),
				fetch: fetch as unknown as typeof globalThis.fetch,
				locals: { session: opts.session ?? owner() },
				params: {}
			}
		};
	}

	it('adds bread through the API, with the price as typed, and goes back to the list', async () => {
		const { event: e, fetch } = event(json(201, product));

		await expect(saveBread(e, null)).rejects.toMatchObject({ status: 303, location: '/admin/bread' });
		const request = sent(fetch);
		expect(request.method).toBe('POST');
		expect(request.url).toBe('http://api.test/api/admin/products');
		expect(request.headers.get('authorization')).toBe('Bearer token');
		expect(await request.json()).toEqual({
			name: 'Rye',
			description: null,
			price: '4,80',
			maxPerOrder: 6,
			onSale: true
		});
	});

	it('updates the given bread with PUT', async () => {
		const { event: e, fetch } = event(json(200, product), { path: '/admin/bread/p1' });

		await expect(saveBread(e, 'p1')).rejects.toMatchObject({ status: 303, location: '/admin/bread' });
		expect(sent(fetch).method).toBe('PUT');
		expect(sent(fetch).url).toBe('http://api.test/api/admin/products/p1');
	});

	it('refuses a session without the catalog permission before calling the API', async () => {
		const { event: e, fetch } = event(json(201, product), { session: owner([]) });

		await expect(saveBread(e, null)).rejects.toMatchObject({ status: 403 });
		expect(fetch).not.toHaveBeenCalled();
	});

	it('returns the form as typed with field errors when it does not validate, without calling the API', async () => {
		const form = { ...goodForm, price: '4,8O' };
		const { event: e, fetch } = event(json(201, product), { form });

		const result = await saveBread(e, null);

		expect(result).toMatchObject({
			status: 400,
			data: { values: { price: '4,8O' }, errors: { price: expect.any(String) } }
		});
		expect(fetch).not.toHaveBeenCalled();
	});

	it('shows the API’s field errors next to the fields', async () => {
		const problem = { status: 400, code: 'catalog.validation', errors: { price: ['Enter a price up to 9999,99.'] } };
		const { event: e } = event(json(400, problem));

		const result = await saveBread(e, null);

		expect(result).toMatchObject({
			status: 400,
			data: { values: { name: 'Rye' }, errors: { price: 'Enter a price up to 9999,99.' } }
		});
	});

	it('sends the owner to sign in again when the API no longer accepts the token', async () => {
		const { event: e } = event(new Response(null, { status: 401 }), { path: '/admin/bread/p1' });

		await expect(saveBread(e, 'p1')).rejects.toMatchObject({
			status: 303,
			location: '/auth/login?client=admin&returnTo=%2Fadmin%2Fbread%2Fp1'
		});
	});

	it.each([
		[404, 404],
		[403, 403],
		[500, 502]
	])('turns an API %i into a %i page', async (apiStatus, pageStatus) => {
		const { event: e } = event(new Response(null, { status: apiStatus }), { path: '/admin/bread/p1' });

		await expect(saveBread(e, 'p1')).rejects.toMatchObject({ status: pageStatus });
	});
});
