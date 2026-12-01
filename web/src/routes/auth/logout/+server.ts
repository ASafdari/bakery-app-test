import { redirect } from '@sveltejs/kit';
import * as client from 'openid-client';
import { SESSION_COOKIE } from '#lib/server/auth.ts';
import { config } from '#lib/server/runtime-config.ts';
import { oidc } from '#lib/server/oidc.ts';
import { deleteSession, getIdToken } from '#lib/server/sessions.ts';
import type { RequestHandler } from './$types';

// POST only, so a link or image can't sign someone out; SvelteKit's origin check covers CSRF.
export const POST: RequestHandler = async ({ locals, cookies }) => {
	const session = locals.session;
	cookies.delete(SESSION_COOKIE, { path: '/' });
	if (!session) redirect(303, '/');

	const idToken = await getIdToken(session.id);
	await deleteSession(session.id);
	const endSession = client.buildEndSessionUrl(await oidc(session.client), {
		post_logout_redirect_uri: new URL('/', config().redirectUri).href,
		...(idToken ? { id_token_hint: idToken } : {})
	});
	redirect(303, endSession.href);
};
