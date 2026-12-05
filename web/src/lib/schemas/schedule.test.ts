import { describe, expect, it } from 'vitest';
import {
	closedDateFrom,
	hoursApiErrors,
	hoursFrom,
	hoursSummary,
	hoursValuesFromApi,
	type HoursValues
} from './schedule.ts';

const form = (fields: Record<string, string>) => {
	const data = new FormData();
	for (const [k, v] of Object.entries(fields)) data.set(k, v);
	return data;
};

// Monday to Saturday open 07:00–14:00, Sunday closed (its times are posted but ignored).
const week = Object.fromEntries(
	['monday', 'tuesday', 'wednesday', 'thursday', 'friday', 'saturday', 'sunday'].flatMap((d) => [
		...(d === 'sunday' ? [] : [[`${d}-open`, 'on']]),
		[`${d}-opens`, '07:00'],
		[`${d}-closes`, '14:00']
	])
);

describe('hoursFrom', () => {
	it('turns the posted week and slot settings into the API input, times with seconds', () => {
		const result = hoursFrom(form({ ...week, slotMinutes: '30', capacityPerSlot: '15', cutoffDayBefore: '18:00' }));

		expect(result.ok && result.input).toEqual({
			week: [
				...['monday', 'tuesday', 'wednesday', 'thursday', 'friday', 'saturday'].map((day) => ({
					day,
					opens: '07:00:00',
					closes: '14:00:00'
				})),
				{ day: 'sunday', opens: null, closes: null }
			],
			slotMinutes: 30,
			capacityPerSlot: 15,
			cutoffDayBefore: '18:00:00'
		});
	});

	it('accepts a time without a leading zero', () => {
		const result = hoursFrom(
			form({ ...week, 'monday-opens': '7:30', slotMinutes: '30', capacityPerSlot: '15', cutoffDayBefore: '6:00' })
		);

		expect(result.ok && result.input.week[0]?.opens).toBe('07:30:00');
		expect(result.ok && result.input.cutoffDayBefore).toBe('06:00:00');
	});

	it('keeps what the owner typed and says what to fix per field', () => {
		const result = hoursFrom(
			form({ ...week, 'friday-closes': '25:00', slotMinutes: '45', capacityPerSlot: 'lots', cutoffDayBefore: '' })
		);

		expect(result.ok).toBe(false);
		expect(!result.ok && Object.keys(result.errors).sort()).toEqual([
			'capacityPerSlot',
			'cutoffDayBefore',
			'friday',
			'slotMinutes'
		]);
		expect(!result.ok && result.values.days[4]).toEqual({
			day: 'friday',
			open: true,
			opens: '07:00',
			closes: '25:00'
		});
	});
});

describe('hoursValuesFromApi', () => {
	it('shows the saved week, a closed day unticked with empty times', () => {
		const values: HoursValues = hoursValuesFromApi({
			week: [
				{ day: 'monday', opens: '07:00:00', closes: '14:00:00' },
				{ day: 'sunday', opens: null, closes: null }
			],
			slotMinutes: 20,
			capacityPerSlot: 9,
			cutoffDayBefore: '17:30:00'
		});

		expect(values.days[0]).toEqual({ day: 'monday', open: true, opens: '07:00', closes: '14:00' });
		expect(values.days[6]).toEqual({ day: 'sunday', open: false, opens: '', closes: '' });
		expect(values).toMatchObject({ slotMinutes: '20', capacityPerSlot: '9', cutoffDayBefore: '17:30' });
	});
});

describe('hoursApiErrors', () => {
	it('maps the API’s week.<day> keys to the day rows', () => {
		expect(
			hoursApiErrors({ errors: { 'week.monday': ['Closing time must be after opening time.'], slotMinutes: ['x'] } })
		).toEqual({ monday: 'Closing time must be after opening time.', slotMinutes: 'x' });
	});
});

describe('hoursSummary', () => {
	it('lists errors in form order, linking each day to its opening time', () => {
		expect(hoursSummary({ capacityPerSlot: 'Enter a number from 1 to 999.', tuesday: 'Closing time …' })).toEqual([
			{ href: '#field-tuesday-opens', label: 'Tuesday', message: 'Closing time …' },
			{ href: '#field-capacityPerSlot', label: 'Orders per slot', message: 'Enter a number from 1 to 999.' }
		]);
	});
});

describe('closedDateFrom', () => {
	it('reads the date and an optional note', () => {
		expect(closedDateFrom(form({ date: '2026-12-31', note: " New Year's Eve " }))).toEqual({
			ok: true,
			input: { date: '2026-12-31', note: "New Year's Eve" }
		});
		expect(closedDateFrom(form({ date: '2026-12-31', note: '' }))).toMatchObject({ input: { note: null } });
	});

	it.each([
		[{ date: '', note: '' }, 'date'],
		[{ date: '31-12-2026', note: '' }, 'date'],
		[{ date: '2026-12-31', note: 'x'.repeat(101) }, 'note']
	])('rejects %j on the %s field', (fields, field) => {
		const result = closedDateFrom(form(fields));
		expect(!result.ok && Object.keys(result.errors)).toContain(field);
	});
});
