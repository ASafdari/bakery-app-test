import { requirePermission } from '#lib/server/auth.ts';
import { Permissions } from '#lib/permissions.ts';
import type { PageServerLoad } from './$types';

// Placeholder until slice 6 builds the approved counter screen.
export const load: PageServerLoad = async (event) => {
	requirePermission(event, Permissions.CounterRead);
	return {};
};
