import { describe, expect, it } from 'vitest';
import { sessionState } from './session-state.ts';

const at = (iso: string) => new Date(iso);
const session = { accessExpiresAt: at('2026-12-01T10:05:00Z'), sessionExpiresAt: at('2026-12-01T18:00:00Z') };

describe('sessionState', () => {
	it('keeps a session whose access token is still fresh', () => {
		expect(sessionState(session, at('2026-12-01T10:00:00Z'))).toBe('valid');
	});

	it('refreshes when the access token expires within 30 seconds', () => {
		expect(sessionState(session, at('2026-12-01T10:04:45Z'))).toBe('refresh');
	});

	it('ends the session once its hard limit has passed, even with a fresh token', () => {
		expect(sessionState({ ...session, accessExpiresAt: at('2026-12-01T18:05:00Z') }, at('2026-12-01T18:00:01Z'))).toBe(
			'expired'
		);
	});
});
