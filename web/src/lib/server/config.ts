import { z } from 'zod';

const schema = z.object({
	DATABASE_URL: z.string().min(1),
	API_URL: z.url(),
	ORIGIN: z.url(),
	OIDC_ISSUER: z.url(),
	OIDC_INTERNAL_URL: z.url().optional(),
	OIDC_COUNTER_CLIENT_ID: z.string().min(1),
	OIDC_COUNTER_CLIENT_SECRET: z.string().min(1),
	OIDC_ADMIN_CLIENT_ID: z.string().min(1),
	OIDC_ADMIN_CLIENT_SECRET: z.string().min(1)
});

export type Config = {
	databaseUrl: string;
	apiUrl: string;
	issuer: URL;
	/** Where the BFF fetches OIDC metadata; inside Docker this is Keycloak's internal address. */
	discoveryUrl: URL;
	redirectUri: string;
	clients: Record<'counter' | 'admin', { id: string; secret: string }>;
};

/** Validates the server environment (security rules: schema at every boundary). Errors name variables, never values. */
export function parseConfig(env: Record<string, string | undefined>): Config {
	const result = schema.safeParse(env);
	if (!result.success) {
		const names = [...new Set(result.error.issues.map((issue) => String(issue.path[0])))];
		throw new Error(`Invalid or missing environment variables: ${names.join(', ')}`);
	}
	const e = result.data;
	return {
		databaseUrl: e.DATABASE_URL,
		apiUrl: e.API_URL,
		issuer: new URL(e.OIDC_ISSUER),
		discoveryUrl: new URL(e.OIDC_INTERNAL_URL ?? e.OIDC_ISSUER),
		redirectUri: new URL('/auth/callback', e.ORIGIN).toString(),
		clients: {
			counter: { id: e.OIDC_COUNTER_CLIENT_ID, secret: e.OIDC_COUNTER_CLIENT_SECRET },
			admin: { id: e.OIDC_ADMIN_CLIENT_ID, secret: e.OIDC_ADMIN_CLIENT_SECRET }
		}
	};
}
