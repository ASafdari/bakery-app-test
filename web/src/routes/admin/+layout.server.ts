import { apiClient, apiFailure } from '#lib/server/api.ts';
import { bakeryFrom } from '#lib/server/admin.ts';
import type { LayoutServerLoad } from './$types';

// The bakery name in the header and the formats (AC-026). Public settings: no permission needed; each page checks its own.
export const load: LayoutServerLoad = async (event) => {
	const { data, response } = await apiClient(event).GET('/api/settings/public');
	if (!data) apiFailure(event, response, 'The bakery details are missing.');
	return { bakery: bakeryFrom(data) };
};
