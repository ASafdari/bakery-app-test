const REFRESH_MARGIN_MS = 30_000;

/** What the request hook does with a stored session at time `now`. */
export function sessionState(
	session: { accessExpiresAt: Date; sessionExpiresAt: Date },
	now: Date
): 'valid' | 'refresh' | 'expired' {
	if (now >= session.sessionExpiresAt) return 'expired';
	if (session.accessExpiresAt.getTime() - now.getTime() <= REFRESH_MARGIN_MS) return 'refresh';
	return 'valid';
}

/**
 * Whether a failed token refresh ends the session. Only Keycloak saying the refresh token is no
 * longer valid (revoked, idle or past its limit) signs the device out; network trouble, a restarting
 * Keycloak or a database hiccup keeps it, so tablets survive deploys (AC-016, QS-005).
 */
export function onRefreshFailure(failure: unknown): 'sign-out' | 'keep' {
	const code = typeof failure === 'object' && failure !== null && 'error' in failure ? failure.error : undefined;
	return code === 'invalid_grant' ? 'sign-out' : 'keep';
}
