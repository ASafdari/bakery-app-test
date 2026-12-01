import { describe, expect, it } from 'vitest';
import {
	authorizationParams,
	clientForPath,
	newSessionId,
	requirePermission,
	safeReturnTo,
	sessionCookieOptions,
	type Session
} from './auth.ts';

const session = (permissions: string[]): Session => ({
	id: 's1',
	subject: 'owner-1',
	client: 'admin',
	permissions,
	accessToken: 'token',
	accessExpiresAt: new Date('2026-12-01T10:05:00Z'),
	sessionExpiresAt: new Date('2026-12-01T18:00:00Z')
});

const event = (path: string, s: Session | null) => ({
	url: new URL(`https://bakery.test${path}`),
	locals: { session: s }
});

describe('clientForPath', () => {
	it.each([
		['/counter', 'counter'],
		['/counter/today', 'counter'],
		['/admin', 'admin'],
		['/admin/bread', 'admin']
	])('uses the %s client for %s', (path, client) => {
		expect(clientForPath(path)).toBe(client);
	});

	it('defaults to the admin client elsewhere', () => {
		expect(clientForPath('/somewhere')).toBe('admin');
	});
});

describe('safeReturnTo', () => {
	const origin = 'https://bakery.test';

	it.each(['/admin', '/counter?q=ana', '/admin/bread#top'])('keeps a same-site path %s', (path) => {
		expect(safeReturnTo(path, origin)).toBe(path);
	});

	it.each([
		'https://evil.test/',
		'//evil.test/x',
		'/\\evil.test',
		'\\evil.test',
		'/\t/evil.test',
		'/\n/evil.test',
		decodeURIComponent('/%09/evil.test'),
		'javascript:alert(1)',
		'',
		null
	])('replaces an unsafe target %j with /', (target) => {
		expect(safeReturnTo(target, origin)).toBe('/');
	});
});

describe('requirePermission', () => {
	it('redirects a visitor without a session to sign in with the right client', () => {
		expect(() => requirePermission(event('/counter?q=ana', null), 'counter.read')).toThrow(
			expect.objectContaining({
				status: 303,
				location: '/auth/login?client=counter&returnTo=%2Fcounter%3Fq%3Dana'
			})
		);
	});

	it('sends a counter session to the admin sign-in when it opens an admin page', () => {
		const counter = { ...session(['counter.read']), client: 'counter' as const };
		expect(() => requirePermission(event('/admin', counter), 'admin.catalog')).toThrow(
			expect.objectContaining({ status: 303, location: '/auth/login?client=admin&returnTo=%2Fadmin' })
		);
	});

	it('refuses a signed-in user without the permission', () => {
		expect(() => requirePermission(event('/admin', session(['counter.read'])), 'admin.catalog')).toThrow(
			expect.objectContaining({ status: 403 })
		);
	});

	it('returns the session when the permission is present', () => {
		const s = session(['admin.catalog']);
		expect(requirePermission(event('/admin', s), 'admin.catalog')).toBe(s);
	});
});

describe('sessions', () => {
	it('creates unguessable url-safe session ids', () => {
		const a = newSessionId();
		const b = newSessionId();
		expect(a).toMatch(/^[A-Za-z0-9_-]{43}$/);
		expect(a).not.toBe(b);
	});

	it('keeps the session cookie away from scripts and other sites', () => {
		const expires = new Date('2026-12-31T00:00:00Z');
		expect(sessionCookieOptions(expires)).toEqual({
			path: '/',
			httpOnly: true,
			secure: true,
			sameSite: 'lax',
			expires
		});
	});
});

describe('authorizationParams', () => {
	it('makes the owner enter the password at every admin sign-in, so the 30-minute idle limit holds', () => {
		expect(authorizationParams('admin')).toEqual({ prompt: 'login' });
	});

	it('lets the counter tablet use its long-lived sign-in', () => {
		expect(authorizationParams('counter')).toEqual({});
	});
});
