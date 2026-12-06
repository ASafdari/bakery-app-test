import { fail, redirect } from '@sveltejs/kit';
import { z } from 'zod';
import { Permissions } from '#lib/permissions.ts';
import { apiErrors } from '#lib/schemas/form.ts';
import { closedDateFrom } from '#lib/schemas/schedule.ts';
import { apiClient, apiFailure } from '#lib/server/api.ts';
import { requirePermission } from '#lib/server/auth.ts';
import type { Actions, PageServerLoad } from './$types';

export const load: PageServerLoad = async (event) => {
	requirePermission(event, Permissions.AdminSchedule);
	const { data, response } = await apiClient(event).GET('/api/admin/closed-dates');
	if (!data) apiFailure(event, response, 'The closed dates are missing.');
	return { dates: data };
};

export const actions: Actions = {
	close: async (event) => {
		requirePermission(event, Permissions.AdminSchedule);
		const parsed = closedDateFrom(await event.request.formData());
		if (!parsed.ok) return fail(400, { values: parsed.values, errors: parsed.errors });

		const { response, error: problem } = await apiClient(event).POST('/api/admin/closed-dates', { body: parsed.input });
		const values = { date: parsed.input.date, note: parsed.input.note ?? '' };
		if (response.status === 400)
			return fail(400, {
				values,
				errors: apiErrors(problem && 'errors' in problem ? problem : undefined, ['date', 'note'])
			});
		if (!response.ok) apiFailure(event, response, 'The closed dates are missing.');
		redirect(303, '/admin/closed-dates');
	},
	reopen: async (event) => {
		requirePermission(event, Permissions.AdminSchedule);
		// The value comes from our own hidden field; anything else is a tampered form.
		const parsed = z.iso.date().safeParse((await event.request.formData()).get('date'));
		if (!parsed.success) return fail(400, { reopenFailed: true });
		const date = parsed.data;
		const { response } = await apiClient(event).DELETE('/api/admin/closed-dates/{date}', {
			params: { path: { date } }
		});
		if (!response.ok) apiFailure(event, response, 'That date isn’t closed.');
		redirect(303, '/admin/closed-dates');
	}
};
