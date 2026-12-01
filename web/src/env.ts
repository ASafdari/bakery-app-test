import { defineEnvVars } from '@sveltejs/kit/env';

// Server-only settings, all private. Declared optional here so `vite build` needs no secrets;
// parseConfig (#lib/server/config.ts) validates them together on first use and names any that are missing.
const optional = { schema: (value: string | undefined) => value || undefined };

export const variables = defineEnvVars({
	DATABASE_URL: optional,
	API_URL: optional,
	ORIGIN: optional,
	OIDC_ISSUER: optional,
	OIDC_INTERNAL_URL: optional,
	OIDC_COUNTER_CLIENT_ID: optional,
	OIDC_COUNTER_CLIENT_SECRET: optional,
	OIDC_ADMIN_CLIENT_ID: optional,
	OIDC_ADMIN_CLIENT_SECRET: optional
});
