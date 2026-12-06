# bakery-app-test

Pre-orders for one bakery: customers reserve bread for a pickup slot on their phone,
staff see who's collecting next on a counter tablet, and the owner manages bread,
hours and settings.

- Spec: `docs/spec.md` · Design: `docs/design.md` · ADRs: `docs/adr/` · UI: `docs/ui/`
- Status: `docs/STATUS.md`

## Run it locally
Needs Docker, the .NET 10 SDK and Bun.

```sh
cp deploy/.env.example deploy/.env   # then set real passwords and secrets
docker compose -f deploy/compose.yaml --env-file deploy/.env up -d --build
```

Customers order at `https://localhost/`. Open `https://localhost/admin` and sign in as `owner` (first-login password from
`OWNER_INITIAL_PASSWORD`; Keycloak asks for a new one), or `https://localhost/counter`
as `shop`.

Placing orders is limited to 10 per 10 minutes per customer address. The BFF reads the
address from Caddy's `X-Forwarded-For` (`ADDRESS_HEADER`, `XFF_DEPTH` in
`deploy/compose.yaml`) and passes it to the API. Keep `/api` off the public Caddy routes:
the API trusts the header the BFF sends.

## Checks
`./run_checks.sh` runs the fast gates (no Docker). The integration tests need Docker:
`dotnet run --project tests/Bakery.Api.IntegrationTests`.
