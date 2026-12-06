import { fail } from '@sveltejs/kit';
import { Permissions } from '#lib/permissions.ts';
import { detailsApiErrors, detailsFrom } from '#lib/schemas/settings.ts';
import { apiClient, apiFailure } from '#lib/server/api.ts';
import { requirePermission } from '#lib/server/auth.ts';
import type { Actions, PageServerLoad } from './$types';

export const load: PageServerLoad = async (event) => {
	requirePermission(event, Permissions.AdminSettings);
	const { data, response } = await apiClient(event).GET('/api/admin/settings');
	if (!data) apiFailure(event, response, 'The bakery details are missing.');
	// Any IANA zone (design: Slice 2 rules); the saved one stays listed even if this runtime doesn't know it.
	const zones = Intl.supportedValuesOf('timeZone');
	return { values: data, timeZones: zones.includes(data.timeZone) ? zones : [data.timeZone, ...zones] };
};

export const actions: Actions = {
	default: async (event) => {
		requirePermission(event, Permissions.AdminSettings);
		const parsed = detailsFrom(await event.request.formData());
		if (!parsed.ok) return fail(400, { values: parsed.values, errors: parsed.errors });

		let result;
		try {
			result = await apiClient(event).PUT('/api/admin/settings', { body: parsed.input });
		} catch (err) {
			// The API didn't answer: keep what the owner typed and say so (approved state admin-09).
			console.error('Saving bakery details failed', { reason: err instanceof Error ? err.message : String(err) });
			return fail(503, { values: parsed.values, saveFailed: true });
		}
		const { response, error: problem } = result;
		if (response.status === 400) return fail(400, { values: parsed.values, errors: detailsApiErrors(problem) });
		// Pickup times are stored in the bakery's zone, so the API refuses a new one while orders are reserved (AC-028).
		if (response.status === 409 && problem && 'code' in problem && problem.code === 'settings.time_zone_locked') {
			const detail = 'detail' in problem && typeof problem.detail === 'string' ? problem.detail : '';
			return fail(409, { values: parsed.values, errors: { timeZone: detail } });
		}
		if (response.status >= 500) return fail(503, { values: parsed.values, saveFailed: true });
		if (!response.ok) apiFailure(event, response, 'The bakery details are missing.');
		return { saved: true };
	}
};
