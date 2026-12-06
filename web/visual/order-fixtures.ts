// Fixture data for the customer order and confirmation states, copied from the approved mockups
// (docs/ui/screens/states/order-*, confirmation-*): "today" is Monday 23 November 2026.
import type { BookingDay, Slot } from '#lib/order/booking.ts';
import type { OrderValues } from '#lib/schemas/order.ts';
import type { Confirmation, CustomerBakery, Product, PublicSchedule } from '#lib/components/order/types.ts';
import { LONG_BAKERY } from './fixtures.ts';

export const customerBakery: CustomerBakery = {
	name: 'Mill Lane Bakery',
	dateFormat: 'weekday-day-month',
	timeFormat: '24h',
	priceFormat: 'euro-dot',
	address: 'Mill Lane 14, Amsterdam',
	phone: '020 555 0134',
	timeZone: 'Europe/Amsterdam',
	privacyNotice: 'We delete your details 30 days after pickup.'
};
export const longCustomerBakery: CustomerBakery = { ...customerBakery, name: LONG_BAKERY };
export const schedule: PublicSchedule = {
	cutoffDayBefore: '18:00:00',
	today: { opens: '07:00:00', closes: '18:00:00' }
};

const product = (n: number, name: string, description: string, priceCents: number, maxPerOrder = 10): Product => ({
	id: `00000000-0000-4000-8000-00000000000${n}`,
	name,
	description,
	priceCents,
	maxPerOrder,
	onSale: true
});
export const products: Product[] = [
	product(1, 'Country sourdough', 'Long-fermented, dark crust', 520),
	product(2, 'Seeded rye', 'Sunflower, pumpkin, flax', 480),
	product(3, 'Baguette', 'Baked through the morning', 190),
	product(4, 'Cinnamon buns, box of 4', 'Cardamom sugar on top', 640),
	product(5, 'Spelt and honey tin loaf', 'Soft, sliceable', 460)
];
export const longProducts: Product[] = [
	product(6, 'Wholemeal spelt, walnut and fig sourdough with a rosemary crust', 'Large, about 1.2 kg', 1280, 6),
	product(3, 'Baguette', 'Baked through the morning', 190, 30)
];

const slot = (start: string, state: Slot['state'] = 'open', remaining = 6): Slot => ({
	start: `${start}:00`,
	state,
	remaining: state === 'full' ? 0 : remaining
});
const saturday: Slot[] = [
	slot('08:00', 'full'),
	slot('08:30'),
	slot('09:00', 'open', 2),
	slot('09:30', 'open', 3),
	slot('10:00', 'full'),
	slot('10:30'),
	slot('11:00'),
	slot('11:30', 'open', 1),
	slot('12:00')
];
const open = saturday.map((s) => ({ ...s, state: 'open' as const, remaining: 6 }));
const dates = ['2026-11-24', '2026-11-25', '2026-11-26', '2026-11-27', '2026-11-28', '2026-11-29', '2026-11-30'];

/** The week as the order page loads it; `change` overrides some days' slots. */
export function week(change: Record<string, Slot[]> = {}): { days: BookingDay[]; slots: Record<string, Slot[]> } {
	const slots: Record<string, Slot[]> = {};
	for (const date of dates)
		slots[date] = change[date] ?? (date === '2026-11-29' ? [] : date === '2026-11-28' ? saturday : open);
	const days = dates.map((date) => {
		const list = slots[date] ?? [];
		const state = list.some((s) => s.state === 'open')
			? 'open'
			: list.some((s) => s.state === 'full')
				? 'full'
				: list.some((s) => s.state === 'too_late')
					? 'too_late'
					: 'closed';
		return { date, state } as BookingDay;
	});
	return { days, slots };
}
/** Every time free, two of them nearly booked (approved order-06). */
export const fewLeft = open.map((s) =>
	s.start === '09:00:00' ? { ...s, remaining: 2 } : s.start === '11:30:00' ? { ...s, remaining: 1 } : s
);
export const allFull = open.map((s) => ({ ...s, state: 'full' as const, remaining: 0 }));
export const tooLate = open.map((s) => ({ ...s, state: 'too_late' as const }));
export const saturdayTaken = saturday.map((s) =>
	s.start === '09:30:00' ? { ...s, state: 'full' as const, remaining: 0 } : s
);

const id = (n: number) => `00000000-0000-4000-8000-00000000000${n}`;
export const chosen: OrderValues = {
	quantities: { [id(1)]: 1, [id(3)]: 2, [id(4)]: 1 },
	date: '2026-11-28',
	slotStart: '09:30',
	name: 'Ana Ruiz',
	email: 'ana.ruiz@example.com',
	phone: ''
};
export const longChosen: OrderValues = { ...chosen, quantities: { [id(6)]: 6, [id(3)]: 24 } };

const line = (name: string, unitPriceCents: number, quantity: number) => ({ name, unitPriceCents, quantity });
export const confirmation: Confirmation = {
	code: 'K7Q2',
	status: 'reserved',
	date: '2026-11-28',
	slotStart: '09:30:00',
	email: 'ana.ruiz@example.com',
	lines: [line('Country sourdough', 520, 1), line('Baguette', 190, 2), line('Cinnamon buns, box of 4', 640, 1)],
	totalCents: 1540,
	cancelUntilDate: '2026-11-27',
	cancelUntilTime: '18:00:00'
};
export const manyConfirmation: Confirmation = {
	...confirmation,
	lines: [
		...confirmation.lines,
		line('Seeded rye', 480, 3),
		line('Spelt and honey tin loaf', 460, 2),
		line('Stollen', 1400, 1)
	],
	totalCents: 5300
};
export const longConfirmation: Confirmation = {
	...confirmation,
	email: 'anastasia.ruiz-van-den-berg@example-bakery-customers.com',
	lines: [
		line('Wholemeal spelt, walnut and fig sourdough with a rosemary crust', 1280, 120),
		line('Baguette', 190, 48)
	],
	totalCents: 162720
};
