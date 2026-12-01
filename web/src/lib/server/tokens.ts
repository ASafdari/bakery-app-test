/** Permissions arrive as the `permissions` claim of the access token (ADR 0002). */
export function permissionsFrom(accessToken: string): string[] {
	const payload = accessToken.split('.')[1];
	if (!payload) return [];
	const base64 = payload.replace(/-/g, '+').replace(/_/g, '/');
	const json = new TextDecoder().decode(Uint8Array.from(atob(base64), (c) => c.charCodeAt(0)));
	const claims = JSON.parse(json) as { permissions?: unknown };
	return Array.isArray(claims.permissions) ? claims.permissions.filter((p): p is string => typeof p === 'string') : [];
}

/**
 * Absolute expiry times from a Keycloak token response. `refresh_expires_in` is the SSO session's
 * remaining life: 30 days for the counter client, 30 minutes idle / 8 hours max for admin.
 */
export function expiryFrom(tokens: { expires_in?: number; refresh_expires_in?: number }, now: Date) {
	const accessExpiresAt = new Date(now.getTime() + (tokens.expires_in ?? 0) * 1000);
	const sessionExpiresAt = tokens.refresh_expires_in
		? new Date(now.getTime() + tokens.refresh_expires_in * 1000)
		: accessExpiresAt;
	return { accessExpiresAt, sessionExpiresAt };
}
