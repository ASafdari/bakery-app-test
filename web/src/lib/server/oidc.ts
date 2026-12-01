import * as client from 'openid-client';
import type { OidcClient } from './auth.ts';
import { config } from './runtime-config.ts';

const configurations = new Map<OidcClient, Promise<client.Configuration>>();

/**
 * Builds the openid-client configuration for one Keycloak client. Metadata comes from the
 * discovery URL (Keycloak's internal address in Docker); the issuer stays the public one,
 * which is what tokens carry.
 */
export function oidc(which: OidcClient): Promise<client.Configuration> {
	let pending = configurations.get(which);
	if (!pending) {
		pending = load(which);
		pending.catch(() => configurations.delete(which));
		configurations.set(which, pending);
	}
	return pending;
}

async function load(which: OidcClient): Promise<client.Configuration> {
	const c = config();
	const wellKnown = new URL(`${c.discoveryUrl.href.replace(/\/$/, '')}/.well-known/openid-configuration`);
	const response = await fetch(wellKnown);
	if (!response.ok) throw new Error(`OIDC discovery failed with ${response.status}`);
	const metadata = (await response.json()) as client.ServerMetadata;
	if (metadata.issuer !== c.issuer.href.replace(/\/$/, '')) {
		throw new Error('OIDC issuer does not match OIDC_ISSUER');
	}
	const { id, secret } = c.clients[which];
	const configuration = new client.Configuration(metadata, id, undefined, client.ClientSecretBasic(secret));
	if (c.discoveryUrl.protocol === 'http:') {
		// Only the container-internal back channel is plain HTTP; browsers always use HTTPS via Caddy.
		client.allowInsecureRequests(configuration);
	}
	return configuration;
}
