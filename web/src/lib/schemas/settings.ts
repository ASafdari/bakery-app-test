import { z } from 'zod';
import type { components } from '#lib/api/schema.js';
import { dateFormats, priceFormats, timeFormats } from '#lib/format.ts';
import { apiErrors, firstErrors, summarize } from './form.ts';

type SettingsInput = components['schemas']['SettingsInput'];
export type DetailsValues = SettingsInput;
export type DetailsErrors = Partial<Record<keyof SettingsInput, string>>;

/** The Bakery details form's labels, in form order (approved mockup admin-09). */
export const detailsLabels: Record<keyof SettingsInput, string> = {
	bakeryName: 'Bakery name',
	address: 'Address',
	phone: 'Phone',
	senderEmail: 'Send emails from',
	timeZone: 'Time zone',
	dateFormat: 'Date format',
	timeFormat: 'Time format',
	priceFormat: 'Price format',
	privacyNotice: 'Privacy notice'
};

const keys = <T extends { key: string }>(list: readonly T[]) => list.map((f) => f.key) as [T['key'], ...T['key'][]];
const max = (n: number) => z.string().trim().max(n, `Use ${n} characters or fewer.`);
const choose = 'Choose one of the listed formats.';

/** Bakery details as posted (AC-026; rules: design, Slice 2). The API checks again. */
const detailsInput = z.object({
	bakeryName: max(80).min(1, 'Enter the bakery’s name.'),
	address: max(200),
	phone: max(30),
	senderEmail: z.union([z.literal(''), z.email('Enter a full email address, like orders@example.com.').max(254)]),
	timeZone: z.string().min(1, 'Choose a time zone from the list.'),
	dateFormat: z.enum(keys(dateFormats), choose),
	timeFormat: z.enum(keys(timeFormats), choose),
	priceFormat: z.enum(keys(priceFormats), choose),
	privacyNotice: max(5000)
});

export function detailsFrom(
	data: FormData
):
	| { ok: true; input: SettingsInput; values: DetailsValues }
	| { ok: false; values: DetailsValues; errors: DetailsErrors } {
	const values = Object.fromEntries(
		(Object.keys(detailsLabels) as (keyof SettingsInput)[]).map((k) => [k, String(data.get(k) ?? '')])
	) as DetailsValues;
	const parsed = detailsInput.safeParse({ ...values, senderEmail: values.senderEmail.trim() });
	return parsed.success
		? { ok: true, input: parsed.data, values }
		: { ok: false, values, errors: firstErrors<keyof SettingsInput>(parsed.error.issues) };
}

export function detailsApiErrors(problem: Parameters<typeof apiErrors>[0]): DetailsErrors {
	return apiErrors(problem, Object.keys(detailsLabels) as (keyof SettingsInput)[]);
}

export function detailsSummary(errors: DetailsErrors) {
	return summarize(errors, detailsLabels);
}
