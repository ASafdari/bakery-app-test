// Which pickup days and times a customer can choose (AC-002, AC-005), from the API's slot lists.
import type { components } from '#lib/api/schema.js';

export type Slot = components['schemas']['SlotDto'];
export type DayState = 'open' | 'full' | 'closed' | 'too_late';
export type BookingDay = { date: string; state: DayState };

/** Days a customer may pick: tomorrow to 7 days ahead. Same-day orders never happen (AC-005). */
export const DAYS_AHEAD = 7;

/** Today's calendar date (yyyy-mm-dd) in the bakery's time zone, whatever the server's zone. */
export function todayIn(timeZone: string, now: Date): string {
	// en-CA formats dates as yyyy-mm-dd.
	return new Intl.DateTimeFormat('en-CA', { timeZone, year: 'numeric', month: '2-digit', day: '2-digit' }).format(now);
}

export function addDays(isoDate: string, days: number): string {
	const [year = 0, month = 1, day = 1] = isoDate.split('-').map(Number);
	// UTC on purpose: calendar arithmetic, so no daylight-saving change can shift the day.
	return new Date(Date.UTC(year, month - 1, day + days)).toISOString().slice(0, 10);
}

export function bookingDates(today: string): string[] {
	return Array.from({ length: DAYS_AHEAD }, (_, i) => addDays(today, i + 1));
}

/** A day is as good as its best slot: one open slot makes it open; otherwise full beats too late beats closed. */
export function dayState(slots: Slot[]): DayState {
	if (slots.some((s) => s.state === 'open')) return 'open';
	if (slots.some((s) => s.state === 'full')) return 'full';
	if (slots.some((s) => s.state === 'too_late')) return 'too_late';
	return 'closed';
}

/** The first day with free times; else the first a customer can still pick (a full one, to say it's full). */
export function defaultDate(days: BookingDay[]): string | undefined {
	return (days.find((d) => d.state === 'open') ?? days.find((d) => d.state === 'full'))?.date;
}

export function nextOpenAfter(days: BookingDay[], date: string): BookingDay | undefined {
	return days.find((d) => d.date > date && d.state === 'open');
}

/** Few places left show as "2 left"; the approved mockups use it for 1 and 2. */
const FEW_LEFT = 2;

export function slotLabel(slot: Slot, selected: boolean): string {
	if (selected) return 'Selected';
	switch (slot.state) {
		case 'full':
			return 'Full';
		case 'too_late':
			return 'Too late';
		case 'closed':
			return 'Closed';
		case 'open':
			return slot.remaining <= FEW_LEFT ? `${slot.remaining} left` : 'Open';
	}
}
