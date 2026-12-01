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

type GuardEvent = { url: URL; locals: { session: Session | null } };

export function clientForPath(path: string): OidcClient {
	return path === '/counter' || path.startsWith('/counter/') ? 'counter' : 'admin';
}

/** Only same-site paths, so the login flow can't be turned into an open redirect. */
export function safeReturnTo(target: string | null | undefined): string {
	if (!target || !target.startsWith('/') || target.startsWith('//') || target.startsWith('/\\')) {
		return '/';
	}
	return target;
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
