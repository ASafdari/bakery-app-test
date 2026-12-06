import { describe, expect, it } from 'vitest';
import {
	addDays,
	bookingDates,
	dayState,
	defaultDate,
	nextOpenAfter,
	slotLabel,
	todayIn,
	type Slot
} from './booking.ts';

const slot = (start: string, state: Slot['state'], remaining = 5): Slot => ({ start, state, remaining });

describe('todayIn', () => {
	it('reads the calendar date in the bakery time zone, not the server one', () => {
		const lateUtc = new Date('2026-11-24T23:30:00Z');

		expect(todayIn('Europe/Amsterdam', lateUtc)).toBe('2026-11-25');
		expect(todayIn('America/New_York', lateUtc)).toBe('2026-11-24');
	});
});

describe('bookingDates', () => {
	it('offers tomorrow to seven days ahead, across a month end', () => {
		expect(bookingDates('2026-11-28')).toEqual([
			'2026-11-29',
			'2026-11-30',
			'2026-12-01',
			'2026-12-02',
			'2026-12-03',
			'2026-12-04',
			'2026-12-05'
		]);
		expect(addDays('2026-12-31', 1)).toBe('2027-01-01');
	});
});

describe('dayState', () => {
	it.each([
		[[], 'closed'],
		[[slot('08:00', 'closed')], 'closed'],
		[[slot('08:00', 'too_late'), slot('08:30', 'too_late')], 'too_late'],
		[[slot('08:00', 'full'), slot('08:30', 'full')], 'full'],
		[[slot('08:00', 'full'), slot('08:30', 'open')], 'open']
	] as const)('sums up a day from its slots (%#)', (slots, state) => {
		expect(dayState([...slots])).toBe(state);
	});
});

describe('defaultDate and nextOpenAfter', () => {
	const days = [
		{ date: '2026-11-25', state: 'too_late' },
		{ date: '2026-11-26', state: 'full' },
		{ date: '2026-11-27', state: 'closed' },
		{ date: '2026-11-28', state: 'open' }
	] as const;

	it('picks the first day with free times', () => {
		expect(defaultDate([...days])).toBe('2026-11-28');
	});

	it('falls back to the first day customers can choose when none has free times', () => {
		expect(defaultDate(days.slice(0, 3))).toBe('2026-11-26');
		expect(defaultDate([{ date: '2026-11-25', state: 'closed' }])).toBeUndefined();
	});

	it('finds the next day with free times after a full one', () => {
		expect(nextOpenAfter([...days], '2026-11-26')?.date).toBe('2026-11-28');
		expect(nextOpenAfter([...days], '2026-11-28')).toBeUndefined();
	});
});

describe('slotLabel', () => {
	it.each([
		[slot('08:00', 'open', 12), false, 'Open'],
		[slot('08:00', 'open', 2), false, '2 left'],
		[slot('08:00', 'open', 1), false, '1 left'],
		[slot('08:00', 'open', 1), true, 'Selected'],
		[slot('08:00', 'full', 0), false, 'Full'],
		[slot('08:00', 'too_late', 3), false, 'Too late'],
		[slot('08:00', 'closed', 3), false, 'Closed']
	] as const)('labels a slot by what a customer can do with it (%#)', (s, selected, label) => {
		expect(slotLabel(s, selected)).toBe(label);
	});
});
