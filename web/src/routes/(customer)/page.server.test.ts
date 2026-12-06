import { describe, expect, it, vi } from 'vitest';
import { json, postEvent, sent } from '#lib/server/test-event.ts';
import { actions, load } from './+page.server.ts';

vi.mock('#lib/server/runtime-config.ts', () => ({ config: () => ({ apiUrl: 'http://api.test' }) }));

const rye = {
	id: '11111111-1111-4111-8111-111111111111',
	name: 'Seeded rye',
	description: null,
	priceCents: 480,
	maxPerOrder: 3,
	onSale: true
};
const order = {
	[`qty-${rye.id}`]: '2',
	date: '2026-11-28',
	slotStart: '09:30',
	name: 'Ana Ruiz',
	email: 'ana.ruiz@example.com',
	phone: ''
};
const run = (name: 'reserve' | 'step' | 'day' | 'slot', e: unknown) =>
	(actions[name] as (e: unknown) => Promise<unknown>)(e);

/** The menu on GET /api/products; `placed` for POST /api/orders. */
const api = (placed: Response | Error) => (request: Request) =>
	new URL(request.url).pathname === '/api/products' ? json(200, [rye]) : placed;

describe('reserve action', () => {
	it('places the order with the customer’s address and opens the confirmation (AC-003)', async () => {
		const placed = json(201, { orderId: 'o-1', code: 'K7Q2', confirmationToken: 'tok en' });
		const { event, fetch } = postEvent('/', order, undefined, api(placed));

		await expect(run('reserve', event)).rejects.toMatchObject({ status: 303, location: '/orders/o-1?t=tok%20en' });
		const request = sent(fetch, '/api/orders');
		expect(request.headers.get('x-forwarded-for')).toBe('203.0.113.7');
		expect(await request.json()).toEqual({
			lines: [{ productId: rye.id, quantity: 2 }],
			date: '2026-11-28',
			slotStart: '09:30:00',
			name: 'Ana Ruiz',
			email: 'ana.ruiz@example.com',
			phone: null
		});
	});

	it('shows each problem next to its field without calling the order API (AC-006)', async () => {
		const { event, fetch } = postEvent('/', { ...order, name: '', email: 'ana@' }, undefined, api(json(201, {})));

		await expect(run('reserve', event)).resolves.toMatchObject({
			status: 400,
			data: { errors: { name: expect.any(String), email: expect.any(String) }, values: { email: 'ana@' } }
		});
		expect(() => sent(fetch, '/api/orders')).toThrow();
	});

	it('puts the API’s field errors on the form', async () => {
		const problem = {
			status: 400,
			code: 'ordering.quantity_over_max',
			errors: { [`lines.${rye.id}`]: ['You can order up to 3 of Seeded rye.'] }
		};
		const { event } = postEvent('/', order, undefined, api(json(400, problem)));

		await expect(run('reserve', event)).resolves.toMatchObject({
			status: 400,
			data: { errors: { [`qty-${rye.id}`]: 'You can order up to 3 of Seeded rye.' } }
		});
	});

	it('keeps the bread and asks for another time when the slot just filled up (AC-004)', async () => {
		const { event } = postEvent('/', order, undefined, api(json(409, { status: 409, code: 'ordering.slot_full' })));

		await expect(run('reserve', event)).resolves.toMatchObject({
			status: 409,
			data: { slotTaken: '09:30', values: { slotStart: '', quantities: { [rye.id]: 2 } } }
		});
	});

	it.each(['ordering.cutoff_passed', 'ordering.day_closed'])('drops a day that closed meanwhile (%s)', async (code) => {
		const { event } = postEvent('/', order, undefined, api(json(409, { status: 409, code })));

		await expect(run('reserve', event)).resolves.toMatchObject({
			status: 409,
			data: { values: { date: '', slotStart: '' } }
		});
	});

	it('says so when this address has ordered too often', async () => {
		const { event } = postEvent('/', order, undefined, api(new Response(null, { status: 429 })));

		await expect(run('reserve', event)).resolves.toMatchObject({
			status: 429,
			data: { rateLimited: true, values: { name: 'Ana Ruiz' } }
		});
	});

	it.each([
		['the connection drops', new TypeError('fetch failed')],
		['the API fails', new Response(null, { status: 500 })]
	])('keeps everything and offers to try again when %s', async (_, failure) => {
		const { event } = postEvent('/', order, undefined, api(failure));

		await expect(run('reserve', event)).resolves.toMatchObject({
			status: 503,
			data: { sendFailed: true, values: { name: 'Ana Ruiz' } }
		});
	});
});

describe('without JavaScript, the page round-trips each choice', () => {
	it('adds one bread up to its maximum', async () => {
		const { event } = postEvent('/', { ...order, step: `${rye.id}:1` }, undefined, api(json(201, {})));

		await expect(run('step', event)).resolves.toMatchObject({ values: { quantities: { [rye.id]: 3 } } });
	});

	it('picks a day and clears the time chosen on another day', async () => {
		const { event } = postEvent('/', { ...order, 'pick-date': '2026-11-27' }, undefined, api(json(201, {})));

		await expect(run('day', event)).resolves.toMatchObject({ values: { date: '2026-11-27', slotStart: '' } });
	});

	it('picks a time', async () => {
		const { event } = postEvent('/', { ...order, 'pick-slot': '10:00' }, undefined, api(json(201, {})));

		await expect(run('slot', event)).resolves.toMatchObject({ values: { slotStart: '10:00', date: '2026-11-28' } });
	});
});

describe('order page load', () => {
	const bakery = { timeZone: 'Europe/Amsterdam' };
	const schedule = { cutoffDayBefore: '18:00:00', today: null };
	const slot = { start: '09:30:00', remaining: 3, state: 'open' };
	const event = (slots: () => Response) => {
		const { event: e } = postEvent('/', {}, undefined, (request) => {
			const path = new URL(request.url).pathname;
			if (path === '/api/products') return json(200, [rye]);
			if (path === '/api/schedule/public') return json(200, schedule);
			return slots();
		});
		return { ...e, parent: async () => ({ bakery }) };
	};
	const run = (e: unknown) => (load as (e: unknown) => Promise<unknown>)(e);

	it('offers the next seven days with their times (AC-002)', async () => {
		const page = (await run(event(() => json(200, [slot])))) as { days: { state: string }[] };

		expect(page.days).toHaveLength(7);
		expect(page.days.every((d) => d.state === 'open')).toBe(true);
	});

	it('says the service is down rather than showing a day as closed when its times fail to load', async () => {
		await expect(run(event(() => new Response(null, { status: 500 })))).rejects.toMatchObject({ status: 502 });
	});
});

describe('the no-JavaScript choices accept only what the page offers', () => {
	it.each([
		['step', { step: 'not-a-product:1' }],
		['day', { 'pick-date': '2026-13-45' }],
		['slot', { 'pick-slot': '<b>' }]
	] as const)('ignores a crafted %s', async (action, field) => {
		const { event } = postEvent('/', { ...order, ...field }, undefined, api(json(201, {})));

		await expect(run(action, event)).resolves.toMatchObject({
			values: { date: '2026-11-28', slotStart: '09:30', quantities: { [rye.id]: 2 } }
		});
	});
});
