import { describe, expect, it } from 'vitest';
import { parseConfig } from './config.ts';

const valid = {
	DATABASE_URL: 'postgres://web:secret@postgres:5432/bakery',
	API_URL: 'http://api:8080',
	ORIGIN: 'https://bakery.example',
	OIDC_ISSUER: 'https://bakery.example/auth/realms/bakery',
	OIDC_COUNTER_CLIENT_ID: 'bakery-counter',
	OIDC_COUNTER_CLIENT_SECRET: 'counter-secret',
	OIDC_ADMIN_CLIENT_ID: 'bakery-admin',
	OIDC_ADMIN_CLIENT_SECRET: 'admin-secret'
};

describe('parseConfig', () => {
	it('reads a complete environment', () => {
		const config = parseConfig(valid);
		expect(config.apiUrl).toBe('http://api:8080');
		expect(config.clients.counter).toEqual({ id: 'bakery-counter', secret: 'counter-secret' });
		expect(config.redirectUri).toBe('https://bakery.example/auth/callback');
		expect(config.discoveryUrl.href).toBe('https://bakery.example/auth/realms/bakery');
	});

	it('discovers Keycloak on the internal network when OIDC_INTERNAL_URL is set', () => {
		const config = parseConfig({ ...valid, OIDC_INTERNAL_URL: 'http://keycloak:8080/auth/realms/bakery' });
		expect(config.discoveryUrl.href).toBe('http://keycloak:8080/auth/realms/bakery');
		expect(config.issuer.href).toBe('https://bakery.example/auth/realms/bakery');
	});

	it('names every missing variable without echoing secret values', () => {
		const { OIDC_ADMIN_CLIENT_SECRET: _secret, DATABASE_URL: _db, ...rest } = valid;
		expect(() => parseConfig(rest)).toThrow(
			/OIDC_ADMIN_CLIENT_SECRET.*DATABASE_URL|DATABASE_URL.*OIDC_ADMIN_CLIENT_SECRET/
		);
	});

	it('rejects an issuer that is not a URL', () => {
		expect(() => parseConfig({ ...valid, OIDC_ISSUER: 'keycloak' })).toThrow(/OIDC_ISSUER/);
	});
});
