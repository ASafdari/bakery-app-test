import { fail } from '@sveltejs/kit';
import { Permissions } from '#lib/permissions.ts';
import { hoursApiErrors, hoursFrom, hoursValuesFromApi } from '#lib/schemas/schedule.ts';
import { apiClient, apiFailure } from '#lib/server/api.ts';
import { requirePermission } from '#lib/server/auth.ts';
import type { Actions, PageServerLoad } from './$types';

export const load: PageServerLoad = async (event) => {
	requirePermission(event, Permissions.AdminSchedule);
	const { data, response } = await apiClient(event).GET('/api/admin/schedule');
	if (!data) apiFailure(event, response, 'The opening hours are missing.');
	return { values: hoursValuesFromApi(data) };
};

export const actions: Actions = {
	default: async (event) => {
		requirePermission(event, Permissions.AdminSchedule);
		const parsed = hoursFrom(await event.request.formData());
		if (!parsed.ok) return fail(400, { values: parsed.values, errors: parsed.errors });

		const { response, error: problem } = await apiClient(event).PUT('/api/admin/schedule', { body: parsed.input });
		if (response.status === 400) return fail(400, { values: parsed.values, errors: hoursApiErrors(problem) });
		if (!response.ok) apiFailure(event, response, 'The opening hours are missing.');
		return { saved: true };
	}
};
