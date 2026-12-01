import { describe, expect, it } from 'vitest';
import {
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
	it.each(['/admin', '/counter?q=ana', '/admin/bread#top'])('keeps a same-site path %s', (path) => {
		expect(safeReturnTo(path)).toBe(path);
	});

	it.each(['https://evil.test/', '//evil.test/x', '/\\evil.test', 'javascript:alert(1)', '', null])(
		'replaces an unsafe target %s with /',
		(target) => {
			expect(safeReturnTo(target)).toBe('/');
		}
	);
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
