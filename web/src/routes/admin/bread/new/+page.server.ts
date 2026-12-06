import { requirePermission } from '#lib/server/auth.ts';
import { saveBread } from '#lib/server/bread.ts';
import { Permissions } from '#lib/permissions.ts';
import type { Actions, PageServerLoad } from './$types';

export const load: PageServerLoad = (event) => {
	requirePermission(event, Permissions.AdminCatalog);
};

export const actions: Actions = { default: (event) => saveBread(event, null) };
