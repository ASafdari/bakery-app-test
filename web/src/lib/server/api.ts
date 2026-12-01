import createClient from 'openapi-fetch';
import type { paths } from '#lib/api/schema.js';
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
