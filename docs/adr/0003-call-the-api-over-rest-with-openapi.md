# 0003. Call the API over REST with an OpenAPI contract

- Status: Accepted 2026-12-01
- Date: 2026-12-01
- Supersedes: none

## Context and problem
The only API consumer is the SvelteKit server. It needs a typed contract and stable
error codes (spec AC-006 field errors).

## Considered options
1. REST + OpenAPI generated from code, RFC 9457 problem details, TS client generated
   with openapi-typescript.
2. GraphQL.
3. gRPC between the BFF and the API.

## Decision
Chosen: **REST + OpenAPI**, because one consumer with simple CRUD and commands gains
nothing from GraphQL, and gRPC adds tooling in Node for no benefit at this size.

## Consequences
- Good: generated types end to end; problem details map directly to form errors.
- Bad / accepted trade-off: the OpenAPI document must stay generated from code and
  checked in CI, or the client drifts.
- Revisit when: a second consumer with different data needs appears.
