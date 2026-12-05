const euros = new Intl.NumberFormat('en-IE', { style: 'currency', currency: 'EUR' });

/** Prices as the customer and owner read them. The owner's format setting (AC-026) arrives in slice 2. */
export function formatPrice(cents: number): string {
	return euros.format(cents / 100);
}
