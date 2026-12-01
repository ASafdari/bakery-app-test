# 0002. Authenticate staff and the owner with self-hosted Keycloak

- Status: Accepted 2026-12-01
- Date: 2026-12-01
- Supersedes: none

## Context and problem
The spec needs an owner login, one shared shop login that stays signed in for 30 days
(AC-016), revoking all staff sessions (AC-025) and sign-in throttling (QS-006). The
security rules require an external OpenID Connect provider and forbid storing
passwords. Licences checked 2026-12-01: Zitadel is AGPL-3.0 (refused by the dependency
rules); Authentik is MIT with proprietary enterprise code in the same repository;
Keycloak is Apache-2.0 (release 26.8.2, 2026-11-05).

## Considered options
1. Self-hosted Keycloak in Compose.
2. Self-hosted Authentik.
3. A hosted OIDC provider.

## Decision
Chosen: **Keycloak, self-hosted**, chosen by the repo owner; Apache-2.0, OIDC
certified, brute-force detection and per-client session limits built in, and an admin
REST API for logging a user out (AC-025). Session limits: shop 30 days (AC-016),
owner 8 hours with a 30-minute idle timeout. The BFF uses authorization code + PKCE and
keeps tokens server-side. The API validates JWTs and authorizes on a `permissions`
claim.

## Consequences
- Good: no passwords in our code; throttling and session limits are configuration.
- Bad / accepted trade-off: one more container (JVM, about 512 MB+ RAM) and its own
  database to back up and upgrade.
- Rule exception: the security rules say "never host our own identity server".
  Self-hosting Keycloak is exactly that; the repo owner accepted it as a deliberate
  exception on 2026-12-01 over a hosted provider (Auth0, Entra External ID, Cognito
  were offered). We run and upgrade Keycloak; we still never store passwords or issue
  tokens in our own code.
- Revisit when: the host can't spare the memory, or Keycloak upgrades become a burden.
