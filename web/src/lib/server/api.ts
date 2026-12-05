import { error, redirect } from '@sveltejs/kit';
import createClient from 'openapi-fetch';
import type { paths } from '#lib/api/schema.js';
import { clientForPath } from './auth.ts';
import { config } from './runtime-config.ts';

/** Typed API client (ADR 0003). Sends the signed-in user's access token; it never reaches the browser. */
export function apiClient(event: { locals: App.Locals; fetch: typeof fetch }) {
	const token = event.locals.session?.accessToken;
	return createClient<paths>({
		baseUrl: config().apiUrl,
		fetch: event.fetch,
		headers: token ? { Authorization: `Bearer ${token}` } : {}
	});
}

/**
 * Ends the request for an API response that isn't usable: 401 (token no longer accepted) signs in again
 * and comes back here; 403 and 404 keep their meaning; anything else is the API being unavailable.
 */
export function apiFailure(event: { url: URL }, response: Response, notFound: string): never {
	if (response.status === 401) {
		const params = new URLSearchParams({
			client: clientForPath(event.url.pathname),
			returnTo: event.url.pathname + event.url.search
		});
		redirect(303, `/auth/login?${params}`);
	}
	if (response.status === 403) error(403, 'You don’t have access to this page.');
	if (response.status === 404) error(404, notFound);
	error(502, 'The bakery service is not answering. Try again in a moment.');
}
