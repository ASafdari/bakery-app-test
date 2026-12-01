import { error, redirect } from '@sveltejs/kit';
import { requirePermission } from '#lib/server/auth.ts';
import { apiClient } from '#lib/server/api.ts';
import { Permissions } from '#lib/permissions.ts';
import type { PageServerLoad } from './$types';

// Placeholder until slice 1 builds the approved admin screens; proves sign-in end to end.
export const load: PageServerLoad = async (event) => {
	requirePermission(event, Permissions.AdminCatalog);
	const { data, response } = await apiClient(event).GET('/api/me');
	if (response.status === 401) redirect(303, `/auth/login?client=admin&returnTo=${encodeURIComponent('/admin')}`);
	if (!data) error(502, 'The bakery service is not answering. Try again in a moment.');
	return { me: data };
};
