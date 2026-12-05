import { z } from 'zod';
import type { components } from '#lib/api/schema.js';
import { apiErrors, firstErrors, summarize } from './form.ts';

type ScheduleInput = components['schemas']['ScheduleInput'];
type ScheduleDto = components['schemas']['ScheduleDto'];

export const weekdays = ['monday', 'tuesday', 'wednesday', 'thursday', 'friday', 'saturday', 'sunday'] as const;
export type Weekday = (typeof weekdays)[number];
export const dayLabels: Record<Weekday, string> = {
	monday: 'Monday',
	tuesday: 'Tuesday',
	wednesday: 'Wednesday',
	thursday: 'Thursday',
	friday: 'Friday',
	saturday: 'Saturday',
	sunday: 'Sunday'
};
/** Slot lengths the owner can choose (design: Slice 2 rules). */
export const slotLengths = [15, 20, 30, 60] as const;

export type DayValues = { day: Weekday; open: boolean; opens: string; closes: string };
export type HoursValues = { days: DayValues[]; slotMinutes: string; capacityPerSlot: string; cutoffDayBefore: string };
type HoursField = Weekday | 'slotMinutes' | 'capacityPerSlot' | 'cutoffDayBefore';
export type HoursErrors = Partial<Record<HoursField, string>>;

const hoursLabels: Record<HoursField, string> = {
	...dayLabels,
	slotMinutes: 'Slot length',
	capacityPerSlot: 'Orders per slot',
	cutoffDayBefore: 'Order by, the day before'
};

// "7:30" or "07:30", sent to the API as "07:30:00".
const clock = z
	.string()
	.trim()
	.regex(/^([01]?\d|2[0-3]):[0-5]\d$/, 'Enter a time like 07:30.')
	.transform((t) => `${t.padStart(5, '0')}:00`);

const slots = z.object({
	slotMinutes: z.coerce
		.number()
		.refine((n) => (slotLengths as readonly number[]).includes(n), 'Choose 15, 20, 30 or 60 minutes.'),
	capacityPerSlot: z.coerce
		.number({ error: 'Enter a number from 1 to 999.' })
		.int('Enter a number from 1 to 999.')
		.min(1, 'Enter a number from 1 to 999.')
		.max(999, 'Enter a number from 1 to 999.'),
	cutoffDayBefore: clock
});

export function hoursFrom(
	data: FormData
): { ok: true; input: ScheduleInput; values: HoursValues } | { ok: false; values: HoursValues; errors: HoursErrors } {
	const text = (key: string) => String(data.get(key) ?? '');
	const values: HoursValues = {
		days: weekdays.map((day) => ({
			day,
			open: data.get(`${day}-open`) === 'on',
			opens: text(`${day}-opens`),
			closes: text(`${day}-closes`)
		})),
		slotMinutes: text('slotMinutes'),
		capacityPerSlot: text('capacityPerSlot'),
		cutoffDayBefore: text('cutoffDayBefore')
	};

	const errors: HoursErrors = {};
	const week = values.days.map((d) => {
		if (!d.open) return { day: d.day, opens: null, closes: null };
		const opens = clock.safeParse(d.opens);
		const closes = clock.safeParse(d.closes);
		if (!opens.success || !closes.success) errors[d.day] = 'Enter opening and closing times like 07:30.';
		return { day: d.day, opens: opens.data ?? null, closes: closes.data ?? null };
	});
	const parsed = slots.safeParse(values);
	if (!parsed.success) Object.assign(errors, firstErrors<HoursField>(parsed.error.issues));

	if (!parsed.success || Object.keys(errors).length > 0) return { ok: false, values, errors };
	return { ok: true, input: { week, ...parsed.data }, values };
}

const hhmm = (time: string | null) => (time ?? '').slice(0, 5);

export function hoursValuesFromApi(schedule: ScheduleDto): HoursValues {
	return {
		days: weekdays.map((day) => {
			const saved = schedule.week.find((d) => d.day === day);
			return { day, open: !!saved?.opens, opens: hhmm(saved?.opens ?? null), closes: hhmm(saved?.closes ?? null) };
		}),
		slotMinutes: String(schedule.slotMinutes),
		capacityPerSlot: String(schedule.capacityPerSlot),
		cutoffDayBefore: hhmm(schedule.cutoffDayBefore)
	};
}

/** API field errors; the API names a day's hours `week.<day>`. */
export function hoursApiErrors(problem: Parameters<typeof apiErrors>[0]): HoursErrors {
	return apiErrors<HoursField>(problem, Object.keys(hoursLabels) as HoursField[], (k) => k.replace(/^week\./, ''));
}

export function hoursSummary(errors: HoursErrors) {
	return summarize(errors, hoursLabels, (key) =>
		(weekdays as readonly string[]).includes(key) ? `field-${key}-opens` : `field-${key}`
	);
}

const closedDate = z.object({
	date: z.iso.date('Choose a date.'),
	note: z
		.string()
		.trim()
		.max(100, 'Use 100 characters or fewer.')
		.transform((n) => (n ? n : null))
});
export type ClosedDateErrors = Partial<Record<'date' | 'note', string>>;
export type ClosedDateValues = { date: string; note: string };
export const closedDateLabels = { date: 'Date', note: 'Note for you' };

export function closedDateFrom(
	data: FormData
):
	| { ok: true; input: components['schemas']['ClosedDateInput'] }
	| { ok: false; values: ClosedDateValues; errors: ClosedDateErrors } {
	const values = { date: String(data.get('date') ?? ''), note: String(data.get('note') ?? '') };
	const parsed = closedDate.safeParse(values);
	return parsed.success
		? { ok: true, input: parsed.data }
		: { ok: false, values, errors: firstErrors<'date' | 'note'>(parsed.error.issues) };
}
