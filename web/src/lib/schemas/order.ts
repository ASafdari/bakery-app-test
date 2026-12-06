import { z } from 'zod';
import type { components } from '#lib/api/schema.js';

type PlaceOrderRequest = components['schemas']['PlaceOrderRequest'];
type Product = Pick<components['schemas']['ProductDto'], 'id' | 'name' | 'maxPerOrder'>;

/** What the order form carries between round trips: quantities by product id, the chosen day and time, details. */
export type OrderValues = {
	quantities: Record<string, number>;
	date: string;
	slotStart: string;
	name: string;
	email: string;
	phone: string;
};
export type OrderErrors = Record<string, string>;

const QTY = 'qty-';
const text = (form: FormData, key: string) => String(form.get(key) ?? '');

export function valuesFrom(form: FormData): OrderValues {
	const quantities: Record<string, number> = {};
	for (const [key, value] of form.entries()) {
		if (key.startsWith(QTY) && /^\d{1,3}$/.test(String(value))) quantities[key.slice(QTY.length)] = Number(value);
	}
	return {
		quantities,
		date: text(form, 'date'),
		slotStart: text(form, 'slotStart'),
		name: text(form, 'name'),
		email: text(form, 'email'),
		phone: text(form, 'phone')
	};
}

/** One more or one fewer of a bread, between none and its maximum per order. */
export function step(values: OrderValues, product: Product, delta: 1 | -1): OrderValues {
	const now = values.quantities[product.id] ?? 0;
	const next = Math.min(product.maxPerOrder, Math.max(0, now + delta));
	return { ...values, quantities: { ...values.quantities, [product.id]: next } };
}

// Phone rule: design, Slice 3 rules. The API checks the same and decides.
const phone = z
	.string()
	.trim()
	.refine(
		(p) => p === '' || (p.length <= 30 && /^[\d +\-().]+$/.test(p) && (p.match(/\d/g)?.length ?? 0) >= 6),
		'Enter a phone number with at least 6 digits, or leave it empty.'
	);

/** The customer's details and choices (AC-006); the design's `placeOrder` schema. */
export const placeOrder = z.object({
	lines: z
		.array(z.object({ productId: z.uuid(), quantity: z.number().int().min(1) }))
		.min(1, 'Choose at least one bread.'),
	date: z.iso.date('Choose a pickup day.'),
	slotStart: z.string().regex(/^\d{2}:\d{2}$/, 'Choose a pickup time.'),
	name: z.string().trim().min(1, 'Enter your name so we can find your order').max(80, 'Use 80 characters or fewer.'),
	email: z
		.string()
		.trim()
		.max(254, 'Enter a full email address, like ana@example.com')
		.pipe(z.email('Enter a full email address, like ana@example.com')),
	phone
});

export function orderFrom(
	form: FormData,
	products: Product[]
):
	| { ok: true; input: PlaceOrderRequest; values: OrderValues }
	| { ok: false; values: OrderValues; errors: OrderErrors } {
	const values = valuesFrom(form);
	const chosen = Object.entries(values.quantities).filter(([, quantity]) => quantity > 0);
	const errors: OrderErrors = {};

	for (const [id, quantity] of chosen) {
		const product = products.find((p) => p.id === id);
		if (!product) errors.lines = 'Some bread is no longer available. Reload the page to see what is.';
		else if (quantity > product.maxPerOrder)
			errors[`${QTY}${id}`] = `You can order up to ${product.maxPerOrder} of ${product.name}.`;
	}

	const parsed = placeOrder.safeParse({
		lines: chosen.map(([productId, quantity]) => ({ productId, quantity })),
		date: values.date,
		slotStart: values.slotStart,
		name: values.name,
		email: values.email,
		phone: values.phone
	});
	if (!parsed.success) {
		for (const issue of parsed.error.issues) errors[String(issue.path[0])] ??= issue.message;
	}
	if (!parsed.success || Object.keys(errors).length > 0) return { ok: false, values, errors };

	const { data } = parsed;
	return {
		ok: true,
		values,
		input: { ...data, slotStart: `${data.slotStart}:00`, phone: data.phone === '' ? null : data.phone }
	};
}

const formFields = ['lines', 'date', 'slotStart', 'name', 'email', 'phone'];

/** The API's field errors on the form: `lines.<id>` lands on that bread's quantity. */
export function orderApiErrors(
	problem: { errors?: Record<string, string[] | undefined> | null } | undefined
): OrderErrors {
	const errors: OrderErrors = {};
	for (const [key, messages] of Object.entries(problem?.errors ?? {})) {
		const field = key.startsWith('lines.') ? `${QTY}${key.slice('lines.'.length)}` : key;
		if ((formFields.includes(field) || field.startsWith(QTY)) && messages?.[0]) errors[field] = messages[0];
	}
	return errors;
}

const labels: Record<string, string> = {
	lines: 'bread',
	date: 'pickup day',
	slotStart: 'pickup time',
	name: 'name',
	email: 'email',
	phone: 'phone number'
};
const counts = ['No', 'One', 'Two', 'Three', 'Four', 'Five', 'Six'];

/** The summary at the top of "Your order" (approved order-02): how many, and a link to each field. */
export function orderSummary(
	errors: OrderErrors,
	products: Product[]
): { title: string; fields: { href: string; label: string }[] } {
	const keys = Object.keys(errors);
	const fields = keys.map((key) =>
		key.startsWith(QTY)
			? { href: `#${key}`, label: products.find((p) => `${QTY}${p.id}` === key)?.name ?? 'bread' }
			: { href: key === 'lines' ? '#bread' : `#field-${key}`, label: labels[key] ?? key }
	);
	const count = counts[keys.length] ?? String(keys.length);
	return { title: keys.length === 1 ? 'One detail needs fixing.' : `${count} details need fixing.`, fields };
}
