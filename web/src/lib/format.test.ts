import { describe, expect, it } from 'vitest';
import { dateFormats, formatDate, formatPrice, formatTime, priceFormats, timeFormats } from './format.ts';

describe('formatPrice', () => {
	it.each([
		[480, 'euro-dot', '€4.80'],
		[5, 'euro-dot', '€0.05'],
		[123450, 'euro-dot', '€1,234.50'],
		[480, 'euro-comma', '€4,80'],
		[123450, 'euro-comma', '€1.234,50'],
		[480, 'comma-euro', '4,80 €'],
		[123450, 'comma-euro', '1.234,50 €']
	] as const)('shows %i cents in %s as %s', (cents, format, text) => {
		expect(formatPrice(cents, format)).toBe(text);
	});

	it('uses €4.80 when no format is given', () => {
		expect(formatPrice(480)).toBe('€4.80');
	});
});

describe('formatDate', () => {
	it.each([
		['weekday-day-month', 'Saturday 28 November'],
		['short-weekday-day-month', 'Sat 28 Nov'],
		['day-month-year-slash', '28/11/2026'],
		['day-month-year-dash', '28-11-2026']
	] as const)('shows 2026-11-28 in %s as %s', (format, text) => {
		expect(formatDate('2026-11-28', format)).toBe(text);
	});

	it('reads the date as a calendar day, whatever the server time zone', () => {
		expect(formatDate('2026-12-01', 'weekday-day-month')).toBe('Tuesday 1 December');
	});
});

describe('formatTime', () => {
	it.each([
		['09:30:00', '24h', '09:30'],
		['18:00', '24h', '18:00'],
		['09:30:00', '12h', '9:30 am'],
		['12:00:00', '12h', '12:00 pm'],
		['00:15:00', '12h', '12:15 am'],
		['18:05', '12h', '6:05 pm']
	] as const)('shows %s in %s as %s', (time, format, text) => {
		expect(formatTime(time, format)).toBe(text);
	});
});

describe('format lists', () => {
	it('labels each choice with an example, defaults first, matching the API keys', () => {
		expect(dateFormats.map((f) => f.key)).toEqual([
			'weekday-day-month',
			'short-weekday-day-month',
			'day-month-year-slash',
			'day-month-year-dash'
		]);
		expect(timeFormats).toEqual([
			{ key: '24h', label: '24-hour (09:30)' },
			{ key: '12h', label: '12-hour (9:30 am)' }
		]);
		expect(priceFormats.map((f) => f.label)).toEqual(['€4.80', '€4,80', '4,80 €']);
		expect(dateFormats[0]?.label).toBe('Saturday 28 November');
	});
});
