-- BFF sessions (design Q4). Owned by the web app; the API never reads this schema.
-- Tokens stay here, server-side; the browser only gets the session id cookie.
CREATE TABLE web_sessions.sessions (
    id              text PRIMARY KEY,           -- 256-bit random, base64url
    subject         text NOT NULL,              -- Keycloak "sub"
    client          text NOT NULL,              -- 'counter' or 'admin' (different session limits)
    permissions     text[] NOT NULL,
    access_token    text NOT NULL,
    refresh_token   text,
    id_token        text,
    access_expires_at  timestamptz NOT NULL,
    session_expires_at timestamptz NOT NULL,    -- hard limit from the client's SSO max
    created_at      timestamptz NOT NULL DEFAULT now(),
    last_seen_at    timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX sessions_subject_idx ON web_sessions.sessions (subject);

-- Short-lived login state (PKCE verifier, state, nonce) between redirect and callback.
CREATE TABLE web_sessions.logins (
    state          text PRIMARY KEY,
    code_verifier  text NOT NULL,
    nonce          text NOT NULL,
    client         text NOT NULL,
    return_to      text NOT NULL,
    created_at     timestamptz NOT NULL DEFAULT now()
);

-- The BFF's own role may use this schema; nothing else is granted to it (no access to module schemas).
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bakery_web') THEN
        GRANT USAGE ON SCHEMA web_sessions TO bakery_web;
        GRANT SELECT, INSERT, UPDATE, DELETE ON web_sessions.sessions, web_sessions.logins TO bakery_web;
    END IF;
END
$$;
