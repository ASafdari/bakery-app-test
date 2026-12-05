import { apiClient, apiFailure } from '#lib/server/api.ts';
import { BAKERY_NAME_UNTIL_SETTINGS } from '#lib/server/admin.ts';
import { requirePermission } from '#lib/server/auth.ts';
import { priceInput, saveBread } from '#lib/server/bread.ts';
import { Permissions } from '#lib/permissions.ts';
import type { Actions, PageServerLoad } from './$types';

export const load: PageServerLoad = async (event) => {
	requirePermission(event, Permissions.AdminCatalog);
	const { data, response } = await apiClient(event).GET('/api/admin/products/{id}', {
		params: { path: { id: event.params.id } }
	});
	if (!data) apiFailure(event, response, 'That bread doesn’t exist.');
	return {
		bakeryName: BAKERY_NAME_UNTIL_SETTINGS,
		name: data.name,
		values: {
			name: data.name,
			description: data.description ?? '',
			price: priceInput(data.priceCents),
			maxPerOrder: String(data.maxPerOrder),
			onSale: data.onSale
		}
	};
};

export const actions: Actions = { default: (event) => saveBread(event, event.params.id) };
