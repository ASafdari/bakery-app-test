import { error, redirect } from '@sveltejs/kit';
import * as client from 'openid-client';
import { SESSION_COOKIE, sessionCookieOptions } from '#lib/server/auth.ts';
import { config } from '#lib/server/runtime-config.ts';
import { oidc } from '#lib/server/oidc.ts';
import { expiryFrom, permissionsFrom } from '#lib/server/tokens.ts';
import { createSession, takeLogin } from '#lib/server/sessions.ts';
import type { RequestHandler } from './$types';

// Anonymous on purpose: Keycloak redirects here; the single-use state ties it to the login we started.
export const GET: RequestHandler = async ({ url, cookies }) => {
	const login = await takeLogin(url.searchParams.get('state') ?? '');
	if (!login) error(400, 'This sign-in link has expired. Start again.');

	const configuration = await oidc(login.client);
	const callbackUrl = new URL(url.pathname + url.search, config().redirectUri);
	const tokens = await client.authorizationCodeGrant(configuration, callbackUrl, {
		pkceCodeVerifier: login.codeVerifier,
		expectedState: login.state,
		expectedNonce: login.nonce
	});
	const claims = tokens.claims();
	if (!claims) error(400, 'Sign-in did not return an identity.');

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
