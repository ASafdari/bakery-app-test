import { error, redirect } from '@sveltejs/kit';

/** Keycloak clients, one per session policy: counter 30 days (AC-016), admin 8 h / 30 min idle (design Q3). */
export type OidcClient = 'counter' | 'admin';

/** A signed-in user as the BFF holds them. Tokens never leave the server (security rules). */
export type Session = {
	id: string;
	subject: string;
	client: OidcClient;
	permissions: string[];
	accessToken: string;
	accessExpiresAt: Date;
	sessionExpiresAt: Date;
};

export const SESSION_COOKIE = 'bakery_session';
export const LOGIN_COOKIE = 'bakery_login';

type GuardEvent = { url: URL; locals: { session: Session | null } };

export function clientForPath(path: string): OidcClient {
	return path === '/counter' || path.startsWith('/counter/') ? 'counter' : 'admin';
}

/**
 * Only same-origin paths, so the login flow can't be turned into an open redirect. The target is
 * resolved the way a browser would (which drops tabs and newlines and treats `\\` as `/`), and
 * anything that lands on another origin, or that the browser would rewrite, is replaced with `/`.
 */
export function safeReturnTo(target: string | null | undefined, origin: string): string {
	if (!target || !target.startsWith('/') || /[\u0000-\u001f\\]/.test(target)) return '/';
	let resolved: URL;
	try {
		resolved = new URL(target, origin);
	} catch {
		return '/';
	}
	if (resolved.origin !== new URL(origin).origin) return '/';
	return resolved.pathname + resolved.search + resolved.hash;
}

/** Extra authorization request parameters per client (design Q3: the owner signs in with a password each time). */
export function authorizationParams(which: OidcClient): Record<string, string> {
	return which === 'admin' ? { prompt: 'login' } : {};
}

/** Ends the request with a sign-in redirect or a 403 unless the session has the permission. */
export function requirePermission(event: GuardEvent, permission: string): Session {
	const session = event.locals.session;
	if (!session) {
		const params = new URLSearchParams({
			client: clientForPath(event.url.pathname),
			returnTo: event.url.pathname + event.url.search
		});
		redirect(303, `/auth/login?${params}`);
	}
	const client = clientForPath(event.url.pathname);
	if (session.client !== client) {
		// A counter session (30 days) never opens admin pages: the owner signs in again with the admin client.
		const params = new URLSearchParams({ client, returnTo: event.url.pathname + event.url.search });
		redirect(303, `/auth/login?${params}`);
	}
	if (!session.permissions.includes(permission)) {
		error(403, 'You don’t have access to this page.');
	}
	return session;
}

export function newSessionId(): string {
	const bytes = crypto.getRandomValues(new Uint8Array(32));
	return btoa(String.fromCharCode(...bytes))
		.replace(/\+/g, '-')
		.replace(/\//g, '_')
		.replace(/=+$/, '');
}

export function sessionCookieOptions(expires: Date) {
	return { path: '/', httpOnly: true, secure: true, sameSite: 'lax' as const, expires };
}

/** Holds the login state for 10 minutes, only on the sign-in routes. */
export function loginCookieOptions() {
	return { path: '/auth', httpOnly: true, secure: true, sameSite: 'lax' as const, maxAge: 600 };
}
