import { describe, expect, it } from 'vitest';
import { detailsFrom, detailsSummary } from './settings.ts';

const details = {
	bakeryName: ' Mill Lane Bakery ',
	address: 'Mill Lane 14, Amsterdam',
	phone: '020 555 0134',
	senderEmail: 'orders@example.com',
	timeZone: 'Europe/Amsterdam',
	dateFormat: 'weekday-day-month',
	timeFormat: '24h',
	priceFormat: 'euro-dot',
	privacyNotice: 'We delete your details 30 days after pickup.'
};
const form = (fields: Record<string, string>) => {
	const data = new FormData();
	for (const [k, v] of Object.entries(fields)) data.set(k, v);
	return data;
};

describe('detailsFrom', () => {
	it('reads the bakery details form into the API input', () => {
		expect(detailsFrom(form(details))).toMatchObject({
			ok: true,
			input: { ...details, bakeryName: 'Mill Lane Bakery' }
		});
	});

	it('allows empty address, phone, sender and privacy notice', () => {
		const result = detailsFrom(form({ ...details, address: '', phone: '', senderEmail: '', privacyNotice: '' }));
		expect(result.ok).toBe(true);
	});

	it.each([
		[{ bakeryName: '' }, 'bakeryName'],
		[{ senderEmail: 'orders@' }, 'senderEmail'],
		[{ timeZone: '' }, 'timeZone'],
		[{ dateFormat: 'dddd' }, 'dateFormat'],
		[{ timeFormat: '13h' }, 'timeFormat'],
		[{ priceFormat: 'dollar' }, 'priceFormat'],
		[{ privacyNotice: 'x'.repeat(5001) }, 'privacyNotice']
	])('rejects %j on the %s field and keeps what was typed', (change, field) => {
		const result = detailsFrom(form({ ...details, ...change }));
		expect(!result.ok && Object.keys(result.errors)).toContain(field);
		expect(!result.ok && result.values).toMatchObject(change);
	});
});

describe('detailsSummary', () => {
	it('links each error to its field, in form order', () => {
		expect(
			detailsSummary({ timeZone: 'Choose a time zone from the list.', bakeryName: 'Enter the bakery’s name.' })
		).toEqual([
			{ href: '#field-bakeryName', label: 'Bakery name', message: 'Enter the bakery’s name.' },
			{ href: '#field-timeZone', label: 'Time zone', message: 'Choose a time zone from the list.' }
		]);
	});
});
