import type { BreadRow } from '#lib/components/admin/BreadList.svelte';
import type { ClosedDate } from '#lib/components/admin/ClosedDates.svelte';
import type { HoursValues } from '#lib/schemas/schedule.ts';
import type { DetailsValues } from '#lib/schemas/settings.ts';

// Sample data matching the approved mockups (docs/ui/screens/build.py). Not real bakery data.
export const BAKERY = 'Mill Lane Bakery';
export const LONG_BAKERY = 'Bakkerij De Gouden Korenschoof en Banketbakkerij Van der Heijden-Smit';

export const bread: BreadRow[] = [
	{ id: '1', name: 'Country sourdough', priceCents: 520, maxPerOrder: 6, onSale: true },
	{ id: '2', name: 'Seeded rye', priceCents: 480, maxPerOrder: 6, onSale: true },
	{ id: '3', name: 'Baguette', priceCents: 190, maxPerOrder: 24, onSale: true },
	{ id: '4', name: 'Stollen', priceCents: 1400, maxPerOrder: 2, onSale: false }
];

export const longBread: BreadRow[] = [
	{
		id: '5',
		name: 'Wholemeal spelt, walnut and fig sourdough with a rosemary crust',
		priceCents: 123450,
		maxPerOrder: 120,
		onSale: true
	},
	{ id: '6', name: 'Baguette', priceCents: 190, maxPerOrder: 240, onSale: true }
];

// admin-04: Monday 07:00–14:00, Tuesday to Friday 07:00–18:00, Saturday 08:00–13:00, Sunday closed.
export const hours: HoursValues = {
	days: [
		{ day: 'monday', open: true, opens: '07:00', closes: '14:00' },
		{ day: 'tuesday', open: true, opens: '07:00', closes: '18:00' },
		{ day: 'wednesday', open: true, opens: '07:00', closes: '18:00' },
		{ day: 'thursday', open: true, opens: '07:00', closes: '18:00' },
		{ day: 'friday', open: true, opens: '07:00', closes: '18:00' },
		{ day: 'saturday', open: true, opens: '08:00', closes: '13:00' },
		{ day: 'sunday', open: false, opens: '', closes: '' }
	],
	slotMinutes: '30',
	capacityPerSlot: '15',
	cutoffDayBefore: '18:00'
};

// The same week with Monday closing before it opens and no capacity: the hours error state.
export const hoursWithErrors: HoursValues = {
	...hours,
	days: hours.days.map((d) => (d.day === 'monday' ? { ...d, opens: '14:00', closes: '07:00' } : d)),
	capacityPerSlot: '0'
};
export const hoursErrors = {
	monday: 'Closing time must be after opening time.',
	capacityPerSlot: 'Enter a number from 1 to 999.'
};

// admin-05 without its affected-orders part, which arrives with Ordering (slice 8).
export const closedDates: ClosedDate[] = [
	{ date: '2026-12-25', note: 'Christmas Day' },
	{ date: '2026-12-26', note: null }
];

// admin-09
export const details: DetailsValues = {
	bakeryName: 'Mill Lane Bakery',
	address: 'Mill Lane 14, Amsterdam',
	phone: '020 555 0134',
	senderEmail: 'orders@example.com',
	timeZone: 'Europe/Amsterdam',
	dateFormat: 'weekday-day-month',
	timeFormat: '24h',
	priceFormat: 'euro-dot',
	privacyNotice:
		'We use your name, email and phone only to prepare and hand over your order. We delete them 30 days after pickup.'
};
export const timeZones = ['Europe/Amsterdam', 'Europe/Berlin', 'Europe/London'];
