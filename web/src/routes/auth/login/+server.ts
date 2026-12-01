import { redirect } from '@sveltejs/kit';
import * as client from 'openid-client';
import {
	LOGIN_COOKIE,
	authorizationParams,
	loginCookieOptions,
	safeReturnTo,
	type OidcClient
} from '#lib/server/auth.ts';
import { config } from '#lib/server/runtime-config.ts';
import { oidc } from '#lib/server/oidc.ts';
import { saveLogin } from '#lib/server/sessions.ts';
import type { RequestHandler } from './$types';

// Anonymous on purpose: this is where signing in starts.
export const GET: RequestHandler = async ({ url, cookies }) => {
	const which: OidcClient = url.searchParams.get('client') === 'counter' ? 'counter' : 'admin';
	const codeVerifier = client.randomPKCECodeVerifier();
	const state = client.randomState();
	const nonce = client.randomNonce();
	const returnTo = safeReturnTo(url.searchParams.get('returnTo'), url.origin);
	await saveLogin({ state, codeVerifier, nonce, client: which, returnTo });
	// Ties the callback to this browser, so a callback URL started elsewhere can't sign it in (login CSRF).
	cookies.set(LOGIN_COOKIE, state, loginCookieOptions());

	const authorizeUrl = client.buildAuthorizationUrl(await oidc(which), {
		redirect_uri: config().redirectUri,
		scope: 'openid',
		code_challenge: await client.calculatePKCECodeChallenge(codeVerifier),
		code_challenge_method: 'S256',
		state,
		nonce,
		...authorizationParams(which)
	});
	redirect(303, authorizeUrl.href);
};
