import type { Handle } from '@sveltejs/kit/hooks';
import * as client from 'openid-client';
import { SESSION_COOKIE, sessionCookieOptions } from '#lib/server/auth.ts';
import { oidc } from '#lib/server/oidc.ts';
import { expiryFrom, permissionsFrom } from '#lib/server/tokens.ts';
import { onRefreshFailure, sessionState } from '#lib/server/session-state.ts';
import { deleteSession, getRefreshToken, getSession, updateTokens } from '#lib/server/sessions.ts';

/** Loads the session for every request and refreshes its tokens server-side when needed. */
export const handle: Handle = async ({ event, resolve }) => {
	event.locals.session = null;
	const id = event.cookies.get(SESSION_COOKIE);
	if (id) {
		const session = await getSession(id);
		const state = session ? sessionState(session, new Date()) : 'expired';
		if (session && state === 'valid') {
			event.locals.session = session;
		} else if (session && state === 'refresh') {
			event.locals.session = await refresh(session.id, session.client);
		} else {
			await deleteSession(id);
		}
		if (event.locals.session) {
			event.cookies.set(
				SESSION_COOKIE,
				event.locals.session.id,
				sessionCookieOptions(event.locals.session.sessionExpiresAt)
			);
		} else {
			event.cookies.delete(SESSION_COOKIE, { path: '/' });
		}
	}
	return resolve(event);
};

async function refresh(id: string, which: 'counter' | 'admin') {
	const refreshToken = await getRefreshToken(id);
	if (!refreshToken) {
		await deleteSession(id);
		return null;
	}
	try {
		const tokens = await client.refreshTokenGrant(await oidc(which), refreshToken);
		const expiry = expiryFrom(tokens, new Date());
		const permissions = permissionsFrom(tokens.access_token);
		await updateTokens(id, {
			accessToken: tokens.access_token,
			refreshToken: tokens.refresh_token ?? null,
			permissions,
			...expiry
		});
		return getSession(id);
	} catch (failure) {
		const action = onRefreshFailure(failure);
		// No tokens or personal data in the log; the request's trace id ties it to the rest.
		console.error('Token refresh failed', {
			client: which,
			action,
			error: failure instanceof Error ? failure.name : 'unknown'
		});
		if (action === 'sign-out') {
			// Revoked by the owner (AC-025), idle too long, or past the session limit.
			await deleteSession(id);
			return null;
		}
		// Keycloak or the network is having a moment: keep the device signed in and retry next request.
		return getSession(id);
	}
}
