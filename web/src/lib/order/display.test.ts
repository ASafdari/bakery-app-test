import { describe, expect, it } from 'vitest';
import { countItems, dayParts, hhmm, keepEndTogether, laterPart } from './display.ts';

describe('order display helpers', () => {
	it('keeps hours and minutes of an API time', () => {
		expect(hhmm('09:30:00')).toBe('09:30');
	});

	it('splits a day into the parts the day picker shows', () => {
		expect(dayParts('2026-11-24')).toEqual({ weekday: 'Tuesday', short: 'Tue', day: 24 });
	});

	it.each([
		['weekday-day-month', '28 November'],
		['short-weekday-day-month', '28 Nov'],
		['day-month-year-slash', '28/11/2026']
	] as const)('shows the date under "See you Saturday" without repeating the weekday (%s)', (format, text) => {
		expect(laterPart('2026-11-28', format)).toBe(text);
	});

	it.each([
		[{}, '0 items'],
		[{ a: 1 }, '1 item'],
		[{ a: 1, b: 3 }, '4 items']
	])('counts the items in the order (%#)', (quantities, text) => {
		expect(countItems(quantities)).toBe(text);
	});

	it.each([
		['Cinnamon buns, box of 4', 'Cinnamon buns, box\u00a0of\u00a04'],
		['Country sourdough', 'Country sourdough'],
		['Baguette', 'Baguette']
	])('keeps a name’s short last word with the two before it, so "4" never wraps alone (%s)', (name, text) => {
		expect(keepEndTogether(name)).toBe(text);
	});
});
