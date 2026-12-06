import { error } from '@sveltejs/kit';
import { bakeryFrom } from '#lib/server/admin.ts';
import { apiClient } from '#lib/server/api.ts';
import type { LayoutServerLoad } from './$types';

/** The bakery's public details for every customer page: name, address, phone, formats, privacy notice (AC-026). */
export const load: LayoutServerLoad = async (event) => {
	const { data } = await apiClient(event).GET('/api/settings/public');
	if (!data) error(502, 'The bakery’s ordering service is not answering. Try again in a moment.');
	return {
		bakery: {
			...bakeryFrom(data),
			address: data.address,
			phone: data.phone,
			timeZone: data.timeZone,
			privacyNotice: data.privacyNotice
		}
	};
};
