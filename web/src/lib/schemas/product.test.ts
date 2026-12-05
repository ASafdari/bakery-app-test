import { describe, expect, it } from 'vitest';
import { errorSummary, productInput } from './product.ts';

// What Object.fromEntries(formData) gives the action: every posted field as a string.
const form = (fields: Record<string, string>) => ({ ...fields });

describe('productInput', () => {
	it('reads a complete form, with a comma price and the on-sale box ticked', () => {
		const result = productInput.safeParse(
			form({
				name: ' Seeded rye ',
				description: 'Sunflower, pumpkin, flax',
				price: '4,80',
				maxPerOrder: '6',
				onSale: 'on'
			})
		);
		expect(result.success && result.data).toEqual({
			name: 'Seeded rye',
			description: 'Sunflower, pumpkin, flax',
			price: '4,80',
			maxPerOrder: 6,
			onSale: true
		});
	});

	it('treats a missing on-sale box as hidden and an empty description as none', () => {
		const result = productInput.safeParse(form({ name: 'Stollen', description: '', price: '14.00', maxPerOrder: '2' }));
		expect(result.success && result.data).toMatchObject({ description: undefined, onSale: false });
	});

	it.each([
		[{ name: '', price: '4.80', maxPerOrder: '6' }, 'name'],
		[{ name: 'Rye', price: '4,8O', maxPerOrder: '6' }, 'price'],
		[{ name: 'Rye', price: '4.805', maxPerOrder: '6' }, 'price'],
		[{ name: 'Rye', price: '4.80', maxPerOrder: '0' }, 'maxPerOrder'],
		[{ name: 'Rye', price: '4.80', maxPerOrder: 'many' }, 'maxPerOrder'],
		[{ name: 'x'.repeat(121), price: '4.80', maxPerOrder: '6' }, 'name']
	])('rejects %j on the %s field', (fields, field) => {
		const result = productInput.safeParse(form(fields));
		expect(result.success).toBe(false);
		expect(result.error?.issues.map((i) => i.path[0])).toContain(field);
	});
});

describe('errorSummary', () => {
	it('lists each field with an error in form order, with its label and message, linking to the field', () => {
		expect(
			errorSummary({ maxPerOrder: 'Enter a number from 1 to 999.', name: 'Enter a name for this bread.' })
		).toEqual([
			{ href: '#field-name', label: 'Name', message: 'Enter a name for this bread.' },
			{ href: '#field-maxPerOrder', label: 'Most per order', message: 'Enter a number from 1 to 999.' }
		]);
	});

	it('is empty when nothing is wrong', () => {
		expect(errorSummary({})).toEqual([]);
	});
});
