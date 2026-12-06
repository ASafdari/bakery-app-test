import { describe, expect, it } from 'vitest';
import { orderApiErrors, orderFrom, orderSummary, step, valuesFrom, type OrderValues } from './order.ts';

const rye = { id: '11111111-1111-4111-8111-111111111111', name: 'Seeded rye', maxPerOrder: 3 };
const buns = { id: '22222222-2222-4222-8222-222222222222', name: 'Cinnamon buns', maxPerOrder: 6 };
const products = [rye, buns];

function form(fields: Record<string, string>): FormData {
	const data = new FormData();
	for (const [k, v] of Object.entries(fields)) data.set(k, v);
	return data;
}

const good = {
	[`qty-${rye.id}`]: '2',
	[`qty-${buns.id}`]: '0',
	date: '2026-11-28',
	slotStart: '09:30',
	name: ' Ana Ruiz ',
	email: ' ana.ruiz@example.com ',
	phone: ''
};

describe('valuesFrom', () => {
	it('reads the quantities, day, time and details the form carries', () => {
		expect(valuesFrom(form(good))).toEqual({
			quantities: { [rye.id]: 2, [buns.id]: 0 },
			date: '2026-11-28',
			slotStart: '09:30',
			name: ' Ana Ruiz ',
			email: ' ana.ruiz@example.com ',
			phone: ''
		});
	});

	it('ignores quantities that are not whole numbers', () => {
		expect(valuesFrom(form({ [`qty-${rye.id}`]: 'lots' })).quantities).toEqual({});
	});
});

describe('step', () => {
	const values: OrderValues = { quantities: { [rye.id]: 2 }, date: '', slotStart: '', name: '', email: '', phone: '' };

	it('adds and removes one, between none and the bread maximum', () => {
		expect(step(values, rye, 1).quantities[rye.id]).toBe(3);
		expect(step(step(values, rye, 1), rye, 1).quantities[rye.id]).toBe(3);
		expect(step(step(step(values, rye, -1), rye, -1), rye, -1).quantities[rye.id]).toBe(0);
		expect(step(values, buns, 1).quantities[buns.id]).toBe(1);
	});
});

describe('orderFrom', () => {
	it('builds the API request from bread with a quantity and trimmed details', () => {
		const result = orderFrom(form(good), products);

		expect(result).toMatchObject({
			ok: true,
			input: {
				lines: [{ productId: rye.id, quantity: 2 }],
				date: '2026-11-28',
				slotStart: '09:30:00',
				name: 'Ana Ruiz',
				email: 'ana.ruiz@example.com',
				phone: null
			}
		});
	});

	it('puts each problem next to its field (AC-006)', () => {
		const result = orderFrom(
			form({ ...good, [`qty-${rye.id}`]: '0', name: ' ', email: 'ana@', phone: 'call me', slotStart: '' }),
			products
		);

		expect(result.ok).toBe(false);
		expect(result.ok ? {} : result.errors).toEqual({
			lines: 'Choose at least one bread.',
			name: 'Enter your name so we can find your order',
			email: 'Enter a full email address, like ana@example.com',
			phone: 'Enter a phone number with at least 6 digits, or leave it empty.',
			slotStart: 'Choose a pickup time.'
		});
	});

	it('refuses more than a bread allows, and bread that is not on the menu', () => {
		const result = orderFrom(
			form({ ...good, [`qty-${rye.id}`]: '4', 'qty-33333333-3333-4333-8333-333333333333': '1' }),
			products
		);

		expect(result.ok ? {} : result.errors).toEqual({
			[`qty-${rye.id}`]: 'You can order up to 3 of Seeded rye.',
			lines: 'Some bread is no longer available. Reload the page to see what is.'
		});
	});

	it.each(['06 1234 5678', '+31 (0)20 555 0134', '020-555.0134'])('accepts the phone number %s', (phone) => {
		expect(orderFrom(form({ ...good, phone }), products).ok).toBe(true);
	});
});

describe('orderApiErrors', () => {
	it('moves the API’s line errors onto that bread and keeps the rest', () => {
		const problem = {
			errors: { [`lines.${rye.id}`]: ['You can order up to 3 of Seeded rye.'], email: ['Bad.'], extra: ['x'] }
		};

		expect(orderApiErrors(problem)).toEqual({
			[`qty-${rye.id}`]: 'You can order up to 3 of Seeded rye.',
			email: 'Bad.'
		});
	});
});

describe('orderSummary', () => {
	it('counts the problems and links each to its field', () => {
		expect(orderSummary({ name: 'x', email: 'y' }, products)).toEqual({
			title: 'Two details need fixing.',
			fields: [
				{ href: '#field-name', label: 'name' },
				{ href: '#field-email', label: 'email' }
			]
		});
		expect(orderSummary({ [`qty-${rye.id}`]: 'x' }, products)).toEqual({
			title: 'One detail needs fixing.',
			fields: [{ href: `#qty-${rye.id}`, label: 'Seeded rye' }]
		});
	});
});
