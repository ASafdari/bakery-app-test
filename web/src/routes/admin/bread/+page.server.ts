import { apiClient, apiFailure } from '#lib/server/api.ts';
import { requirePermission } from '#lib/server/auth.ts';
import { Permissions } from '#lib/permissions.ts';
import type { PageServerLoad } from './$types';

export const load: PageServerLoad = async (event) => {
	requirePermission(event, Permissions.AdminCatalog);
	const { data, response } = await apiClient(event).GET('/api/admin/products');
	if (!data) apiFailure(event, response, 'The bread list is not there.');
	return { products: data };
};
