import { error, redirect } from '@sveltejs/kit';
import * as client from 'openid-client';
import { LOGIN_COOKIE, SESSION_COOKIE, sessionCookieOptions } from '#lib/server/auth.ts';
import { config } from '#lib/server/runtime-config.ts';
import { oidc } from '#lib/server/oidc.ts';
import { expiryFrom, permissionsFrom } from '#lib/server/tokens.ts';
import { createSession, deleteSession, takeLogin } from '#lib/server/sessions.ts';
import type { RequestHandler } from './$types';

const notCompleted = 'Sign-in did not complete. Start again.';

// Anonymous on purpose: Keycloak redirects here. The single-use state must match this browser's login cookie.
export const GET: RequestHandler = async ({ url, cookies }) => {
	const state = url.searchParams.get('state') ?? '';
	const browserState = cookies.get(LOGIN_COOKIE);
	cookies.delete(LOGIN_COOKIE, { path: '/auth' });
	if (!state || state !== browserState) error(400, notCompleted);

	const login = await takeLogin(state);
	if (!login) error(400, 'This sign-in link has expired. Start again.');
	if (url.searchParams.has('error')) error(400, notCompleted); // cancelled or refused at Keycloak

	let tokens: Awaited<ReturnType<typeof client.authorizationCodeGrant>>;
	try {
		tokens = await client.authorizationCodeGrant(
			await oidc(login.client),
			new URL(url.pathname + url.search, config().redirectUri),
			{ pkceCodeVerifier: login.codeVerifier, expectedState: login.state, expectedNonce: login.nonce }
		);
	} catch (failure) {
		console.error('OIDC code exchange failed', { error: failure instanceof Error ? failure.name : 'unknown' });
		error(400, notCompleted);
	}
	const claims = tokens.claims();
	if (!claims) error(400, notCompleted);

	// A fresh session id at every sign-in (no session fixation); any earlier session on this browser ends.
	const previous = cookies.get(SESSION_COOKIE);
	if (previous) await deleteSession(previous);
	const session = await createSession({
		subject: claims.sub,
		client: login.client,
		permissions: permissionsFrom(tokens.access_token),
		accessToken: tokens.access_token,
		refreshToken: tokens.refresh_token ?? null,
		idToken: tokens.id_token ?? null,
		...expiryFrom(tokens, new Date())
	});
	cookies.set(SESSION_COOKIE, session.id, sessionCookieOptions(session.sessionExpiresAt));
	redirect(303, login.returnTo);
};
