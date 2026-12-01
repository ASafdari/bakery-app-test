import { newSessionId, type OidcClient, type Session } from './auth.ts';
import { db } from './db.ts';

type Row = {
	id: string;
	subject: string;
	client: OidcClient;
	permissions: string[];
	access_token: string;
	access_expires_at: Date;
	session_expires_at: Date;
};

const toSession = (r: Row): Session => ({
	id: r.id,
	subject: r.subject,
	client: r.client,
	permissions: r.permissions,
	accessToken: r.access_token,
	accessExpiresAt: r.access_expires_at,
	sessionExpiresAt: r.session_expires_at
});

export type NewSession = Omit<Session, 'id'> & { refreshToken: string | null; idToken: string | null };

export async function createSession(s: NewSession): Promise<Session> {
	const id = newSessionId();
	await db().query('DELETE FROM web_sessions.sessions WHERE session_expires_at < now()');
	await db().query(
		`INSERT INTO web_sessions.sessions
		 (id, subject, client, permissions, access_token, refresh_token, id_token, access_expires_at, session_expires_at)
		 VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9)`,
		[
			id,
			s.subject,
			s.client,
			s.permissions,
			s.accessToken,
			s.refreshToken,
			s.idToken,
			s.accessExpiresAt,
			s.sessionExpiresAt
		]
	);
	return { ...s, id };
}

export async function getSession(id: string): Promise<Session | null> {
	const { rows } = await db().query<Row>(
		`UPDATE web_sessions.sessions SET last_seen_at = now() WHERE id = $1
		 RETURNING id, subject, client, permissions, access_token, access_expires_at, session_expires_at`,
		[id]
	);
	return rows[0] ? toSession(rows[0]) : null;
}

export async function getRefreshToken(id: string): Promise<string | null> {
	const { rows } = await db().query<{ refresh_token: string | null }>(
		'SELECT refresh_token FROM web_sessions.sessions WHERE id = $1',
		[id]
	);
	return rows[0]?.refresh_token ?? null;
}

export async function getIdToken(id: string): Promise<string | null> {
	const { rows } = await db().query<{ id_token: string | null }>(
		'SELECT id_token FROM web_sessions.sessions WHERE id = $1',
		[id]
	);
	return rows[0]?.id_token ?? null;
}

export async function updateTokens(
	id: string,
	t: {
		accessToken: string;
		refreshToken: string | null;
		accessExpiresAt: Date;
		sessionExpiresAt: Date;
		permissions: string[];
	}
): Promise<void> {
	await db().query(
		`UPDATE web_sessions.sessions
		 SET access_token = $2, refresh_token = COALESCE($3, refresh_token), access_expires_at = $4,
		     session_expires_at = $5, permissions = $6
		 WHERE id = $1`,
		[id, t.accessToken, t.refreshToken, t.accessExpiresAt, t.sessionExpiresAt, t.permissions]
	);
}

export async function deleteSession(id: string): Promise<void> {
	await db().query('DELETE FROM web_sessions.sessions WHERE id = $1', [id]);
}

/** Ends every BFF session of one user (AC-025 uses it for the shop user). */
export async function revokeAllFor(subject: string): Promise<number> {
	const { rowCount } = await db().query('DELETE FROM web_sessions.sessions WHERE subject = $1', [subject]);
	return rowCount ?? 0;
}

export type PendingLogin = { state: string; codeVerifier: string; nonce: string; client: OidcClient; returnTo: string };

export async function saveLogin(l: PendingLogin): Promise<void> {
	// Abandoned logins expire after 10 minutes; clear them here so anonymous calls can't grow the table.
	await db().query("DELETE FROM web_sessions.logins WHERE created_at < now() - interval '10 minutes'");
	await db().query(
		'INSERT INTO web_sessions.logins (state, code_verifier, nonce, client, return_to) VALUES ($1, $2, $3, $4, $5)',
		[l.state, l.codeVerifier, l.nonce, l.client, l.returnTo]
	);
}

/** Single use, and only within 10 minutes of starting the login. */
export async function takeLogin(state: string): Promise<PendingLogin | null> {
	const { rows } = await db().query<{
		state: string;
		code_verifier: string;
		nonce: string;
		client: OidcClient;
		return_to: string;
	}>(
		`DELETE FROM web_sessions.logins WHERE state = $1 AND created_at > now() - interval '10 minutes'
		 RETURNING state, code_verifier, nonce, client, return_to`,
		[state]
	);
	const r = rows[0];
	return r
		? { state: r.state, codeVerifier: r.code_verifier, nonce: r.nonce, client: r.client, returnTo: r.return_to }
		: null;
}
