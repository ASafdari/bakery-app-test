// Date, time and price formats the owner picks on Bakery details (AC-026; keys and examples: design, Slice 2 rules).
// Hand-built rather than Intl so every page and email renders the same text whatever the server's locale data.

export type DateFormat =
	'weekday-day-month' | 'short-weekday-day-month' | 'day-month-year-slash' | 'day-month-year-dash';
export type TimeFormat = '24h' | '12h';
export type PriceFormat = 'euro-dot' | 'euro-comma' | 'comma-euro';

const weekdays = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
const months = [
	'January',
	'February',
	'March',
	'April',
	'May',
	'June',
	'July',
	'August',
	'September',
	'October',
	'November',
	'December'
];
const two = (n: number) => String(n).padStart(2, '0');

/** Prices as the customer and owner read them, in the bakery's price format. */
export function formatPrice(cents: number, format: PriceFormat = 'euro-dot'): string {
	const [group, decimal] = format === 'euro-dot' ? [',', '.'] : ['.', ','];
	const euros = String(Math.floor(cents / 100)).replace(/\B(?=(\d{3})+(?!\d))/g, group);
	const amount = `${euros}${decimal}${two(cents % 100)}`;
	return format === 'comma-euro' ? `${amount} €` : `€${amount}`;
}

/** A calendar date (ISO yyyy-mm-dd, as the API sends it) in the bakery's date format. */
export function formatDate(isoDate: string, format: DateFormat): string {
	const [year = 0, month = 1, day = 1] = isoDate.split('-').map(Number);
	// UTC on purpose: the date is a calendar day, not an instant, so no time zone may shift it.
	const weekday = weekdays[new Date(Date.UTC(year, month - 1, day)).getUTCDay()] ?? '';
	const monthName = months[month - 1] ?? '';
	switch (format) {
		case 'weekday-day-month':
			return `${weekday} ${day} ${monthName}`;
		case 'short-weekday-day-month':
			return `${weekday.slice(0, 3)} ${day} ${monthName.slice(0, 3)}`;
		case 'day-month-year-slash':
			return `${two(day)}/${two(month)}/${year}`;
		case 'day-month-year-dash':
			return `${two(day)}-${two(month)}-${year}`;
	}
}

/** A time of day (HH:mm or HH:mm:ss, as the API sends it) in the bakery's time format. */
export function formatTime(time: string, format: TimeFormat): string {
	const [hours = 0, minutes = 0] = time.split(':').map(Number);
	if (format === '24h') return `${two(hours)}:${two(minutes)}`;
	return `${hours % 12 || 12}:${two(minutes)} ${hours < 12 ? 'am' : 'pm'}`;
}

const example = { date: '2026-11-28', time: '09:30', cents: 480 };

export const dateFormats = (
	['weekday-day-month', 'short-weekday-day-month', 'day-month-year-slash', 'day-month-year-dash'] as const
).map((key) => ({ key, label: formatDate(example.date, key) }));

export const timeFormats = [
	{ key: '24h', label: `24-hour (${formatTime(example.time, '24h')})` },
	{ key: '12h', label: `12-hour (${formatTime(example.time, '12h')})` }
] as const satisfies { key: TimeFormat; label: string }[];

export const priceFormats = (['euro-dot', 'euro-comma', 'comma-euro'] as const).map((key) => ({
	key,
	label: formatPrice(example.cents, key)
}));
