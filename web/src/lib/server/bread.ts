import { fail, redirect } from '@sveltejs/kit';
import type { BreadValues } from '#lib/components/admin/BreadForm.svelte';
import { Permissions } from '#lib/permissions.ts';
import type { components } from '#lib/api/schema.js';
import { fieldErrors, productInput, type FieldErrors } from '#lib/schemas/product.ts';
import { apiClient, apiFailure } from './api.ts';
import { requirePermission } from './auth.ts';

const formFields = ['name', 'description', 'price', 'maxPerOrder', 'onSale'] as const;

/** Price as the edit form shows it: digits and a dot (the owner may type a comma; AC-027). */
export function priceInput(cents: number): string {
	return (cents / 100).toFixed(2);
}

export function valuesFrom(data: FormData): BreadValues {
	const text = (key: string) => String(data.get(key) ?? '');
	return {
		name: text('name'),
		description: text('description'),
		price: text('price'),
		maxPerOrder: text('maxPerOrder'),
		onSale: data.get('onSale') === 'on'
	};
}

type ValidationProblem = components['schemas']['HttpValidationProblemDetails'];

export function apiFieldErrors(problem: Pick<ValidationProblem, 'errors'> | undefined): FieldErrors {
	const result: FieldErrors = {};
	for (const field of formFields) {
		const message = problem?.errors?.[field]?.[0];
		if (message) result[field] = message;
	}
	return result;
}

type Event = Parameters<typeof requirePermission>[0] & {
	request: Request;
	fetch: typeof fetch;
	locals: App.Locals;
	params: Record<string, string>;
};

/** Creates (no id) or updates bread from the posted form. Every failure returns the form as typed. */
export async function saveBread(event: Event, id: string | null) {
	requirePermission(event, Permissions.AdminCatalog);
	const data = await event.request.formData();
	const values = valuesFrom(data);
	const parsed = productInput.safeParse(Object.fromEntries(data));
	if (!parsed.success) return fail(400, { values, errors: fieldErrors(parsed.error.issues) });

	const api = apiClient(event);
	const body = { ...parsed.data, description: parsed.data.description ?? null };
	const { response, error: problem } = id
		? await api.PUT('/api/admin/products/{id}', { params: { path: { id } }, body })
		: await api.POST('/api/admin/products', { body });

	if (response.status === 400)
		return fail(400, { values, errors: apiFieldErrors(problem && 'errors' in problem ? problem : undefined) });
	if (!response.ok) apiFailure(event, response, 'That bread doesn’t exist any more.');
	redirect(303, '/admin/bread');
}
