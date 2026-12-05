import type { BreadRow } from '#lib/components/admin/BreadList.svelte';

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
