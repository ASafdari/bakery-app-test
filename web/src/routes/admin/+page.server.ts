import { requirePermission } from '#lib/server/auth.ts';
import { apiClient } from '#lib/server/api.ts';
import { Permissions } from '#lib/permissions.ts';
import type { PageServerLoad } from './$types';

// Placeholder until slice 1 builds the approved admin screens; proves sign-in end to end.
export const load: PageServerLoad = async (event) => {
	requirePermission(event, Permissions.AdminCatalog);
	const { data } = await apiClient(event).GET('/api/me');
	return { me: data ?? null };
};
