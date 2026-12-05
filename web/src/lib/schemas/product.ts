import { z } from 'zod';

/** The admin bread form, as posted (AC-020). The API checks again; this gives errors without a round trip. */
export const productInput = z.object({
	name: z.string().trim().min(1, 'Enter a name for this bread.').max(120, 'Use 120 characters or fewer.'),
	description: z
		.string()
		.trim()
		.max(200, 'Use 200 characters or fewer.')
		.optional()
		.transform((d) => (d ? d : undefined)),
	// AC-027: a comma or a dot, up to two decimals.
	price: z
		.string()
		.trim()
		.regex(/^\d{1,4}([.,]\d{1,2})?$/, 'Use digits with a comma or dot, like 4,80.'),
	maxPerOrder: z.coerce
		.number({ error: 'Enter a number from 1 to 999.' })
		.int('Enter a number from 1 to 999.')
		.min(1, 'Enter a number from 1 to 999.')
		.max(999, 'Enter a number from 1 to 999.'),
	onSale: z
		.literal('on')
		.optional()
		.transform((v) => v === 'on')
});

export type ProductInput = z.output<typeof productInput>;
export type FieldErrors = Partial<Record<keyof ProductInput, string>>;

/** First message per field, for showing next to each input. */
export function fieldErrors(issues: { path: PropertyKey[]; message: string }[]): FieldErrors {
	const errors: FieldErrors = {};
	for (const issue of issues) {
		const key = String(issue.path[0]) as keyof ProductInput;
		errors[key] ??= issue.message;
	}
	return errors;
}

/** The form's labels, in form order; the edit form and its error summary both use them. */
export const fieldLabels = {
	name: 'Name',
	description: 'Description',
	price: 'Price in €',
	maxPerOrder: 'Most per order',
	onSale: 'On sale to customers'
} as const satisfies Record<keyof ProductInput, string>;

/** Error summary entries, in form order, each linking to its field (design: Accessibility). */
export function errorSummary(errors: FieldErrors): { href: string; label: string; message: string }[] {
	return (Object.keys(fieldLabels) as (keyof ProductInput)[]).flatMap((field) => {
		const message = errors[field];
		return message ? [{ href: `#field-${field}`, label: fieldLabels[field], message }] : [];
	});
}
