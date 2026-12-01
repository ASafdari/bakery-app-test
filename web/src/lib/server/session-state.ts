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
