/** One line of a form's error summary, linking to the field (design: Accessibility). */
export type SummaryItem = { href: string; label: string; message: string };

/** Summary lines for the fields with errors, in the order of `labels` (the form's order). */
export function summarize<K extends string>(
	errors: Partial<Record<K, string>>,
	labels: Record<K, string>,
	fieldId: (key: K) => string = (key) => `field-${key}`
): SummaryItem[] {
	return (Object.keys(labels) as K[]).flatMap((key) => {
		const message = errors[key];
		return message ? [{ href: `#${fieldId(key)}`, label: labels[key], message }] : [];
	});
}

/** First message per top-level field from Zod issues, for showing next to each input. */
export function firstErrors<K extends string>(
	issues: { path: PropertyKey[]; message: string }[]
): Partial<Record<K, string>> {
	const errors: Partial<Record<K, string>> = {};
	for (const issue of issues) {
		const key = String(issue.path[0]) as K;
		errors[key] ??= issue.message;
	}
	return errors;
}

/** First message per field from an API validation problem, keeping only the form's fields. */
export function apiErrors<K extends string>(
	problem: { errors?: Record<string, string[] | undefined> | null } | undefined,
	fields: readonly K[],
	rename: (apiKey: string) => string = (k) => k
): Partial<Record<K, string>> {
	const result: Partial<Record<K, string>> = {};
	for (const [apiKey, messages] of Object.entries(problem?.errors ?? {})) {
		const key = rename(apiKey) as K;
		if (fields.includes(key) && messages?.[0]) result[key] = messages[0];
	}
	return result;
}
