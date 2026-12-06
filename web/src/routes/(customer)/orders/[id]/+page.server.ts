import { error } from '@sveltejs/kit';
import { apiClient } from '#lib/server/api.ts';
import type { PageServerLoad } from './$types';

/** The confirmation page (AC-003). The link's token is the only key; a wrong one looks like a missing order. */
export const load: PageServerLoad = async (event) => {
	// The page shows the customer's email behind a token link: no shared or browser cache keeps it.
	event.setHeaders({ 'cache-control': 'no-store' });
	const { data, response } = await apiClient(event).GET('/api/orders/{id}/confirmation', {
		params: { path: { id: event.params.id }, query: { t: event.url.searchParams.get('t') ?? '' } }
	});
	if (response.status === 404) error(404, 'We couldn’t find that order. Check the link in your confirmation email.');
	if (!data) error(502, 'The bakery’s ordering service is not answering. Try again in a moment.');
	return { order: data };
};
