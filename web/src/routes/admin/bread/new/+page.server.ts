import { BAKERY_NAME_UNTIL_SETTINGS } from '#lib/server/admin.ts';
import { requirePermission } from '#lib/server/auth.ts';
import { saveBread } from '#lib/server/bread.ts';
import { Permissions } from '#lib/permissions.ts';
import type { Actions, PageServerLoad } from './$types';

export const load: PageServerLoad = (event) => {
	requirePermission(event, Permissions.AdminCatalog);
	return { bakeryName: BAKERY_NAME_UNTIL_SETTINGS };
};

export const actions: Actions = { default: (event) => saveBread(event, null) };
