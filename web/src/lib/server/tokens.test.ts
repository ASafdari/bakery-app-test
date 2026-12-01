import { describe, expect, it } from 'vitest';
import { expiryFrom, permissionsFrom } from './tokens.ts';

const jwt = (claims: object) =>
	`h.${btoa(JSON.stringify(claims)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '')}.s`;

describe('permissionsFrom', () => {
	it('reads the permissions claim', () => {
		expect(permissionsFrom(jwt({ permissions: ['counter.read', 'counter.write'] }))).toEqual([
			'counter.read',
			'counter.write'
		]);
	});

	it.each([[jwt({})], [jwt({ permissions: 'admin.catalog' })], ['not-a-jwt']])(
		'treats a missing or malformed claim as no permissions',
		(token) => {
			expect(permissionsFrom(token)).toEqual([]);
		}
	);
});

describe('expiryFrom', () => {
	const now = new Date('2026-12-01T10:00:00Z');

	it('turns the token lifetimes into absolute times', () => {
		expect(expiryFrom({ expires_in: 300, refresh_expires_in: 1800 }, now)).toEqual({
			accessExpiresAt: new Date('2026-12-01T10:05:00Z'),
			sessionExpiresAt: new Date('2026-12-01T10:30:00Z')
		});
	});

	it('ends the session with the access token when Keycloak gives no refresh lifetime', () => {
		expect(expiryFrom({ expires_in: 300 }, now).sessionExpiresAt).toEqual(new Date('2026-12-01T10:05:00Z'));
	});
});
