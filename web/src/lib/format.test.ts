import { describe, expect, it } from 'vitest';
import { formatPrice } from './format.ts';

describe('formatPrice', () => {
	it.each([
		[480, '€4.80'],
		[5, '€0.05'],
		[123450, '€1,234.50']
	])('shows %i cents as %s', (cents, text) => {
		expect(formatPrice(cents)).toBe(text);
	});
});
