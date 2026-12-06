// Small text helpers for the customer pages; the bakery's own formats come from #lib/format.ts.
import { formatDate, type DateFormat } from '#lib/format.ts';

/** HH:MM of an API time (HH:MM:SS), as the forms post it. */
export const hhmm = (time: string) => time.slice(0, 5);

export function dayParts(isoDate: string): { weekday: string; short: string; day: number } {
	const weekday = formatDate(isoDate, 'weekday-day-month').split(' ')[0] ?? '';
	return { weekday, short: weekday.slice(0, 3), day: Number(isoDate.slice(8, 10)) };
}

/** The date without its weekday, for the line under "See you Saturday at 09:30" (approved confirmation-01). */
export function laterPart(isoDate: string, format: DateFormat): string {
	const text = formatDate(isoDate, format);
	return format === 'weekday-day-month' || format === 'short-weekday-day-month' ? text.replace(/^\S+\s/, '') : text;
}

export function countItems(quantities: Record<string, number>): string {
	const n = Object.values(quantities).reduce((sum, q) => sum + q, 0);
	return n === 1 ? '1 item' : `${n} items`;
}

/** A name ending in a short word ("box of 4") keeps its last three words on one line, so the end never strands. */
export function keepEndTogether(name: string): string {
	const words = name.split(' ');
	if (words.length < 4 || (words.at(-1)?.length ?? 0) > 2) return name;
	return `${words.slice(0, -3).join(' ')} ${words.slice(-3).join(' ')}`;
}
