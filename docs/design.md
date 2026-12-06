# Bakery pre-orders: Design

Status: Approved 2026-12-01 · Spec: [spec](spec.md) (Approved 2026-11-23) · UI: [brief](ui/brief.md) (Approved 2026-12-01) ·
ADRs: [0001](adr/0001-use-sveltekit-bff-and-dotnet-modular-monolith.md),
[0002](adr/0002-authenticate-staff-and-owner-with-keycloak.md),
[0003](adr/0003-call-the-api-over-rest-with-openapi.md),
[0004](adr/0004-push-counter-updates-over-websockets.md),
[0005](adr/0005-enforce-slot-capacity-in-postgres.md),
[0006](adr/0006-send-email-through-an-outbox-over-smtp.md)

## Context
```mermaid
flowchart LR
  cust[Customer phone] -->|HTTPS| caddy[Caddy: TLS, routing]
  tab[Counter tablet] -->|HTTPS + WSS| caddy
  owner[Owner tablet/laptop] -->|HTTPS| caddy
  caddy -->|/ | web[web: SvelteKit BFF]
  caddy -->|/live| api
  web -->|REST + bearer token| api[api: ASP.NET Core modular monolith]
  web -->|OIDC code flow| kc[Keycloak]
  api -->|admin REST: logout user| kc
  api --> db[(Postgres: bakery db)]
  kc --> kcdb[(Postgres: keycloak db)]
  api -->|SMTP| relay[SMTP relay]
  relay --> inbox[Customer inbox]
```
One host, Docker Compose: `caddy`, `web`, `api`, `migrator` (one-shot), `postgres`
(two databases: `bakery`, `keycloak`), `keycloak`.

## Decisions
| Decision | Choice | ADR |
|---|---|---|
| System shape | SvelteKit BFF (all UI, sessions) + ASP.NET Core modular monolith (data, rules, jobs) | [0001](adr/0001-use-sveltekit-bff-and-dotnet-modular-monolith.md) |
| Identity | Keycloak (Apache-2.0), self-hosted; owner and one shared shop user; tokens stay in the BFF | [0002](adr/0002-authenticate-staff-and-owner-with-keycloak.md) |
| Client API style | REST + OpenAPI generated from code; RFC 9457 problem details; typed TS client generated from the OpenAPI document | [0003](adr/0003-call-the-api-over-rest-with-openapi.md) |
| Service-to-service | None beyond BFF → API. gRPC doesn't fit: one consumer, a browser-facing team, and OpenAPI already gives a typed client | [0003](adr/0003-call-the-api-over-rest-with-openapi.md) |
| Counter live updates | WebSockets, ASP.NET Core built-in middleware, fed by Postgres `LISTEN/NOTIFY`; browser native `WebSocket` | [0004](adr/0004-push-counter-updates-over-websockets.md) |
| Slot capacity | Conditional update on a per-slot counter row in the order transaction | [0005](adr/0005-enforce-slot-capacity-in-postgres.md) |
| Email | Module outbox in the order transaction → Notifications module → SMTP via MailKit, retry with backoff for 24 h | [0006](adr/0006-send-email-through-an-outbox-over-smtp.md) |
| Async work | In-process `BackgroundService`s (outbox dispatch, email sender, retention). No broker | in 0006 |
| Data access | EF Core with one `DbContext` and one Postgres schema per module | — |
| Migrations | EF Core migrations applied by the `migrator` container; expand/contract | — |
| Observability | OpenTelemetry traces + metrics (OTLP), JSON console logs, `/health/live`, `/health/ready` | — |

## Components and responsibilities
Each .NET module is one project with its own schema and `DbContext`. Modules call each
other only through the module's public API class (in-process). No module reads another
module's tables.

| Module | Owns (schema) | Endpoints | Jobs |
|---|---|---|---|
| **Catalog** (`catalog`) | products: name, description, price, max per order, on sale | `GET /api/products`, `/api/admin/products*` | — |
| **Scheduling** (`scheduling`) | weekly opening hours, slot length, slot capacity, cutoff time, closed dates; slot calculation | `GET /api/slots`, `/api/admin/schedule*`, `/api/admin/closed-dates*` | — |
| **Settings** (`settings`) | bakery name, address, phone, sender email, time zone, date/time/price format, privacy notice | `GET /api/settings/public`, `/api/admin/settings` | — |
| **Ordering** (`ordering`) | orders, lines (name + price snapshot), slot counters, order code, cancel token hash, status, email status, outbox; erasure and retention | `POST /api/orders`, `GET /api/orders/{id}/confirmation`, `/api/cancel/*`, `/api/counter/*`, `/api/admin/orders*`, `/live` | outbox dispatcher, retention job |
| **Notifications** (`notifications`) | email messages, attempts, next try | — | email sender |
| **Staff** (no tables) | revoking staff sessions in Keycloak | `/api/admin/staff-sessions*` | — |

**web (SvelteKit)**: customer pages (anonymous), `/counter` (permission `counter.*`),
`/admin` (permission `admin.*`). Holds the OIDC session server-side; the browser gets
only an HttpOnly session cookie. Validates every form with Zod before calling the API.

## Main flow
```mermaid
sequenceDiagram
  participant C as Customer browser
  participant W as web (SvelteKit)
  participant A as api
  participant DB as Postgres
  participant N as Notifications worker
  participant T as Counter tablet
  C->>W: POST /?/reserve (form)
  W->>W: Zod validate
  W->>A: POST /api/orders
  A->>A: Catalog.GetForOrder, Scheduling.GetSlot, Settings.TimeZone
  A->>DB: BEGIN, then UPDATE slot_counters SET booked = booked + 1 WHERE booked is below capacity
  alt 0 rows
    A-->>W: 409 ordering.slot_full
    W-->>C: "09:30 just filled up"
  else 1 row
    A->>DB: INSERT order, lines and outbox(OrderPlaced), NOTIFY orders_changed, COMMIT
    A-->>W: 201 {orderId, code, confirmationToken}
    W-->>C: 303 → /orders/{id}?t=… (confirmation)
    DB-->>A: NOTIFY orders_changed
    A-->>T: WS message orders_changed (date 2026-11-28)
    T->>W: GET /counter/today (refetch)
    A->>N: outbox dispatcher → Notifications.Enqueue(OrderConfirmation)
    N->>N: send via SMTP, retry with backoff up to 24 h
  end
```

## API contract
All under `/api`, JSON, errors as RFC 9457 `application/problem+json` with
`code` = `<area>.<reason>` and, for validation, `errors` per field. Exception (repo owner,
2026-12-05): a body that can't be bound (malformed JSON, wrong JSON types, empty) gets
ASP.NET's own 400 without `code`; only a broken client sends one, never the BFF. Anonymous endpoints
are marked `AllowAnonymous` with a comment saying why; everything else needs a bearer
token and a permission.

| Operation | Auth | Request | Response | Error codes |
|---|---|---|---|---|
| `GET /products` | anonymous (public menu) | — | `ProductDto[]` (on sale only) | — |
| `GET /slots?date=` | anonymous | ISO date | `SlotDto[]` {start, remaining, state: open/full/closed/too_late} | `scheduling.out_of_window` |
| `GET /settings/public` | anonymous | — | `PublicSettingsDto` | — |
| `GET /schedule/public` | anonymous (order page header, cancel-until) | — | `PublicScheduleDto` {cutoffDayBefore, today: {opens, closes} \| null} | — |
| `POST /orders` | anonymous, rate limited | `PlaceOrderRequest` {lines[{productId, quantity}], date, slotStart, name, email, phone?} | 201 `PlacedOrderDto` {orderId, code, confirmationToken} | `ordering.validation`, `ordering.slot_full`, `ordering.cutoff_passed`, `ordering.day_closed`, `ordering.quantity_over_max`, `ordering.product_unavailable` |
| `GET /orders/{id}/confirmation?t=` | anonymous, needs the confirmation token | — | `ConfirmationDto` | `ordering.not_found` (also for a wrong token) |
| `GET /cancel?t=` | anonymous, needs the cancel token | — | `CancelPreviewDto` {canCancel, cutoff, order} | `cancel.invalid_link` |
| `POST /cancel` | anonymous, needs the cancel token | {token} | 204 | `cancel.invalid_link`, `cancel.too_late`, `cancel.already_cancelled` |
| `GET /counter/orders?date=today&q=&status=` | `counter.read` | — | `CounterSlotDto[]` | — |
| `POST /counter/orders/{id}/collect` | `counter.write` | — | 200 `CounterOrderDto` | `ordering.not_found`, `ordering.wrong_status` |
| `POST /counter/orders/{id}/no-show` | `counter.write` | — | 200 | same |
| `POST /counter/orders/no-show-passed` | `counter.write` | {date} | 200 {count} | — |
| `POST /counter/orders/{id}/undo` | `counter.write` | — | 200 | `ordering.undo_not_today` |
| `GET /live/ticket` | `counter.read` | — | {ticket} (single use, 30 s) | — |
| `GET /live?ticket=` (WebSocket) | ticket | — | messages `orders_changed` | 401 |
| `/admin/products` CRUD | `admin.catalog` | `ProductInput` {name, description?, price: string, maxPerOrder, onSale} | `ProductDto` | `catalog.validation`, `catalog.not_found` |
| `/admin/schedule` GET/PUT | `admin.schedule` | `ScheduleInput` | `ScheduleDto` | `scheduling.validation` |
| `/admin/closed-dates` GET/POST/DELETE | `admin.schedule` | {date, note?} | `ClosedDateDto` (+ affected orders from Ordering) | `scheduling.validation` |
| `/admin/settings` GET/PUT | `admin.settings` | `SettingsInput` | `SettingsDto` | `settings.validation`, `settings.time_zone_locked` (409, whole save refused) |
| `/admin/orders?q=` | `admin.orders` | — | `AdminOrderDto[]` (email status included) | — |
| `POST /admin/orders/erase` | `admin.orders` | {orderCode? , email?, phone?} | {erasedOrders} | `ordering.not_found` |
| `POST /admin/staff-sessions/revoke` | `admin.staff` | — | {revokedSessions} | `staff.idp_unavailable` |

Prices travel as strings in `PlaceOrderRequest`/`ProductInput` ("4,80" or "4.80",
AC-027) and as integer cents in DTOs. The BFF formats them with the owner's price format.

## Program design
C# for the API (`src/`), TypeScript for the BFF (`web/`). Public types and signatures
only. `Result<T>` is the repo's result type (`Bakery.SharedKernel`), carrying either a
value or an `Error(string Code, string Message, IReadOnlyDictionary<string,string[]>? Fields)`.

### Slice 0: walking skeleton
- **Types and signatures:**
  ```csharp
  // src/Bakery.SharedKernel/Result.cs
  public sealed record Error(string Code, string Message, IReadOnlyDictionary<string, string[]>? Fields = null);
  public readonly record struct Result<T> { public bool IsSuccess { get; } public T? Value { get; } public Error? Error { get; }
      public static Result<T> Ok(T value); public static Result<T> Fail(Error error); }
  public static class ResultHttp { public static IResult ToHttp<T>(this Result<T> r, Func<T, IResult> ok); } // problem details mapping
  // src/Bakery.SharedKernel/Permissions.cs
  public static class Permissions { public const string CounterRead = "counter.read", CounterWrite = "counter.write",
      AdminCatalog = "admin.catalog", AdminSchedule = "admin.schedule", AdminSettings = "admin.settings",
      AdminOrders = "admin.orders", AdminStaff = "admin.staff"; }
  // src/Bakery.Api/Program.cs: host wiring, auth (JwtBearer against Keycloak), policies per permission,
  //   OpenAPI, ProblemDetails, OpenTelemetry, health checks, module registration
  public static class CatalogModule { public static IServiceCollection AddCatalog(this IServiceCollection s, IConfiguration c);
      public static IEndpointRouteBuilder MapCatalog(this IEndpointRouteBuilder e); } // same pattern per module
  // src/Bakery.Migrator/Program.cs: applies every module's migrations in order, then exits
  ```
  ```ts
  // web/src/lib/server/api.ts
  export function apiClient(event: RequestEvent): Client<paths>; // openapi-fetch, adds bearer from the session
  // web/src/lib/server/auth.ts
  export type Session = { sub: string; permissions: string[]; expiresAt: number };
  export function requirePermission(event: RequestEvent, permission: string): Session; // throws redirect/403
  // web/src/hooks.server.ts: loads the session cookie, refreshes tokens server-side
  ```
- **Where it lives:** `src/Bakery.SharedKernel/`, `src/Bakery.Api/`, `src/Bakery.Migrator/`,
  `web/src/lib/server/`, `deploy/compose.yaml`, `deploy/Caddyfile`,
  `deploy/keycloak/realm-bakery.json`, `web/src/lib/styles/tokens.css` (generated by
  `tools/tokens.py` from `docs/ui/tokens.json`), `web/static/fonts/` (Baloo 2,
  Atkinson Hyperlegible + digit override from `docs/ui/fonts/app-fonts.css`).
- **Call flow:** `GET /health/ready → HealthChecks(Npgsql) → 200`; `web /admin → hooks.server.ts → no session → redirect to Keycloak → callback → session row → /admin`.
- **Seams:** none beyond module registration.

### Slice 1: owner manages bread (AC-020, AC-023, AC-027)
- **Types and signatures:**
  ```csharp
  // src/Bakery.Catalog/
  public sealed record ProductDto(Guid Id, string Name, string? Description, int PriceCents, int MaxPerOrder, bool OnSale);
  public sealed record ProductInput(string Name, string? Description, string Price, int MaxPerOrder, bool OnSale);
  public static class PriceParser { public static Result<int> ParseCents(string input); } // "4,80" | "4.80" → 480 (AC-027)
  public sealed class CatalogService {
      public Task<IReadOnlyList<ProductDto>> ListAsync(bool onSaleOnly, CancellationToken ct);
      public Task<Result<ProductDto>> CreateAsync(ProductInput input, CancellationToken ct);
      public Task<Result<ProductDto>> UpdateAsync(Guid id, ProductInput input, CancellationToken ct);
      public Task<IReadOnlyDictionary<Guid, ProductForOrder>> GetForOrderAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct); } // public module API
  public sealed record ProductForOrder(Guid Id, string Name, int PriceCents, int MaxPerOrder, bool OnSale);
  ```
  ```ts
  // web/src/routes/admin/bread/+page.server.ts: load → GET /admin/products; actions: create, update
  // web/src/lib/schemas/product.ts
  export const productInput = z.object({ name: z.string().trim().min(1).max(120), description: z.string().max(200).optional(),
    price: z.string().regex(/^\d+([.,]\d{1,2})?$/), maxPerOrder: z.coerce.number().int().min(1).max(999), onSale: z.boolean() });
  ```
- **Where:** `src/Bakery.Catalog/{CatalogService.cs, PriceParser.cs, CatalogDbContext.cs, CatalogEndpoints.cs}`;
  `web/src/routes/admin/bread/`, `web/src/lib/components/ui/` (Button, Field, Badge, Dialog wrappers).
- **Call flow:** `form ?/update → zod → PUT /api/admin/products/{id} → CatalogEndpoints.Update → CatalogService.UpdateAsync → db.SaveChangesAsync`.
- **Seams:** none.

### Slice 2: owner sets hours, slots, closed dates and bakery details (AC-021, AC-022, AC-024 dates, AC-026)
- **Types and signatures:**
  ```csharp
  // src/Bakery.Scheduling/
  public sealed record ScheduleInput(IReadOnlyList<DayHours> Week, int SlotMinutes, int CapacityPerSlot, TimeOnly CutoffDayBefore);
  public sealed record DayHours(DayOfWeek Day, TimeOnly? Opens, TimeOnly? Closes);
  public enum SlotState { Open, Full, Closed, TooLate }
  public sealed record SlotDto(TimeOnly Start, int Remaining, SlotState State);
  public sealed class ScheduleService {
      public Task<Result<ScheduleDto>> SaveAsync(ScheduleInput input, CancellationToken ct);
      public Task<Result<ClosedDateDto>> CloseDateAsync(DateOnly date, string? note, CancellationToken ct);
      public Task ReopenDateAsync(DateOnly date, CancellationToken ct);
      public Task<SlotPlan> GetSlotPlanAsync(DateOnly date, CancellationToken ct); } // public module API: slot starts + capacity + closed/too-late
  public sealed record SlotPlan(DateOnly Date, bool Closed, bool TooLate, int Capacity, IReadOnlyList<TimeOnly> Starts);
  public static class BookingWindow { public static bool IsBookable(DateOnly date, DateTimeOffset now, TimeZoneInfo tz, TimeOnly cutoff); } // today..+7, previous-day cutoff
  // src/Bakery.Settings/
  public sealed record SettingsInput(string BakeryName, string Address, string Phone, string SenderEmail, string TimeZone,
      string DateFormat, string TimeFormat, string PriceFormat, string PrivacyNotice);
  public sealed class SettingsService { public Task<Result<SettingsDto>> SaveAsync(SettingsInput i, CancellationToken ct); // settings.time_zone_locked (AC-028)
      public Task<BakeryClock> GetClockAsync(CancellationToken ct); } // public module API
  public sealed record BakeryClock(TimeZoneInfo Zone, DateOnly Today, DateTimeOffset Now);
  ```
- **Where:** `src/Bakery.Scheduling/`, `src/Bakery.Settings/`; `web/src/routes/admin/{hours,closed-dates,details}/`.
- **Call flow:** `GET /api/slots?date → SlotsEndpoint → ScheduleService.GetSlotPlanAsync + Ordering.SlotCounters.RemainingAsync → SlotDto[]` (the Ordering part lands in slice 3; slice 2 returns capacity as remaining).
- **Seams:** `TimeProvider` injected into `BookingWindow` callers (time is a test seam).
- **Rules (repo owner, 2026-12-05; spec and mockups left them open):**
  - Slot length 15, 20, 30 or 60 minutes. Slots start at opening time, one every slot
    length; the last slot ends by closing time. Opens before closes, at least one slot apart.
  - Orders per slot 1–999. Cutoff ("order by, the day before"): any time of day.
  - Closed dates: today or later only; note up to 100 characters.
  - Formats are keys from fixed lists. Date: `weekday-day-month` "Saturday 28 November"
    (default), `short-weekday-day-month` "Sat 28 Nov", `day-month-year-slash` "28/11/2026",
    `day-month-year-dash` "28-11-2026". Time: `24h` "09:30" (default), `12h` "9:30 am".
    Price: `euro-dot` "€4.80" (default), `euro-comma` "€4,80", `comma-euro` "4,80 €".
  - Time zone: any IANA zone, checked with `TimeZoneInfo.FindSystemTimeZoneById`.
    The API image is `aspnet:*-noble-chiseled-extra` (tzdata and ICU); plain chiseled has neither.
  - A fresh install is seeded by the migrations: every weekday closed, 30-minute slots,
    15 per slot (spec Q4), cutoff 18:00; bakery name "Bakery", address, phone, sender email
    and privacy notice empty, time zone Europe/Amsterdam, default formats.

### Slice 3: customer places an order (AC-001–AC-006, QS-001, QS-007)
- **Types and signatures:**
  ```csharp
  // src/Bakery.Ordering/
  public sealed record PlaceOrderRequest(IReadOnlyList<LineRequest> Lines, DateOnly Date, TimeOnly SlotStart,
      string Name, string Email, string? Phone);
  public sealed record LineRequest(Guid ProductId, int Quantity);
  public sealed record PlacedOrderDto(Guid OrderId, string Code, string ConfirmationToken);
  public sealed class PlaceOrderHandler { public Task<Result<PlacedOrderDto>> HandleAsync(PlaceOrderRequest req, CancellationToken ct); }
  public sealed class SlotCounters { public Task<IReadOnlyDictionary<TimeOnly, int>> BookedAsync(DateOnly date, CancellationToken ct); } // public module API
  public enum OrderStatus { Reserved, Collected, NoShow, Cancelled }
  public static class OrderCode { public static string New(RandomNumberGenerator rng); } // 4 chars, no 0/O/1/I
  public sealed class FutureOrders { public Task<bool> HasFutureReservedAsync(DateOnly today, CancellationToken ct); } // public module API, used by Settings (AC-028)
  ```
  ```ts
  // web/src/routes/(customer)/+page.server.ts: load → products, settings, slots(date); actions.reserve → zod → POST /orders → 303
  // web/src/routes/(customer)/orders/[id]/+page.server.ts: load → GET /orders/{id}/confirmation?t
  // web/src/lib/schemas/order.ts
  export const placeOrder = z.object({ lines: z.array(z.object({ productId: z.string().uuid(), quantity: z.coerce.number().int().min(1) })).min(1),
    date: z.string().date(), slotStart: z.string().regex(/^\d{2}:\d{2}$/), name: z.string().trim().min(1).max(80),
    email: z.string().trim().email().max(254), phone: z.string().trim().max(30).optional() });
  ```
- **Where:** `src/Bakery.Ordering/{PlaceOrderHandler.cs, OrderingDbContext.cs, OrderCode.cs, SlotCounters.cs, OrderEndpoints.cs}`;
  `web/src/routes/(customer)/`.
- **Call flow:**
  ```
  POST /api/orders → OrderEndpoints.Place → PlaceOrderHandler.HandleAsync
    → Catalog.GetForOrderAsync (on sale, max per order) → Scheduling.GetSlotPlanAsync (closed, too late, capacity)
    → BEGIN → UPDATE ordering.slot_counters SET booked = booked + 1 WHERE date=@d AND start=@s AND booked < @capacity
       (INSERT … ON CONFLICT DO NOTHING first) → 0 rows ⇒ Fail(ordering.slot_full)
    → INSERT order + lines (name, price snapshot) + outbox(OrderPlaced) → NOTIFY orders_changed → COMMIT
  ```
- **Seams:** none new in the design; one added by the decision below (`IFutureOrders`).
- **Rules (repo owner, 2026-12-06; spec and design left them open):**
  - AC-028: Settings can't reference Ordering (Ordering → Scheduling → Settings would make a
    cycle). Settings declares `IFutureOrders` (count of reserved orders after today);
    Ordering's `FutureOrders` implements it; `Bakery.Api` registers it.
  - Rate limit (Q2): `/api` isn't exposed through Caddy, so the API only sees the BFF's
    address. The BFF takes the client address from Caddy's `X-Forwarded-For`
    (adapter-node `ADDRESS_HEADER`, `XFF_DEPTH`) and sends it to the API as
    `X-Forwarded-For`; the API's `RateLimiter` partitions on it.
  - Phone (AC-006): optional; when given, at most 30 characters of digits, spaces,
    `+ - ( ) .`, with at least 6 digits.
  - QS-007: e2e runs an axe scan (`@axe-core/playwright` 4.14.1, dev only, approved).
  - Order page header and cancel-until text (approved order-01…08) need opening hours and
    the cutoff: new anonymous `GET /api/schedule/public` → `PublicScheduleDto`
    {cutoffDayBefore, today: {opens, closes} | null}.
  - AC-028: a save that changes the time zone while reserved orders exist after today is
    refused whole (409 `settings.time_zone_locked`, with the count); nothing is saved.
    Saves that keep the time zone are never blocked.
  - Rate limit hit (429): the order page shows the order-07 alert with "Too many orders from
    this connection. Try again in a few minutes. Nothing was reserved."; the form keeps its values.
  - Slots: `GET /api/slots` stays in Scheduling; remaining counts come through a seam
    Scheduling declares (`IBookedSlots`), implemented by Ordering's `SlotCounters`
    (same reason as `IFutureOrders`).
  - Order page load (repo owner, 2026-12-06): every bookable day's slots (tomorrow to +7) load
    with the page, because the day picker shows Closed / Too late per day. The approved
    "loading pickup times" state (order-04) therefore never occurs and isn't built.
  - The order page links to `/privacy`, which shows the owner's privacy notice text (AC-026).

### Slice 4: confirmation email and the "email not sent" flag (AC-007, AC-008)
- **Types and signatures:**
  ```csharp
  // src/Bakery.Ordering/Outbox/
  public sealed record OutboxMessage(Guid Id, string Type, string PayloadJson, DateTimeOffset CreatedAt, DateTimeOffset? DispatchedAt);
  public sealed class OutboxDispatcher : BackgroundService { } // reads ordering.outbox, calls Notifications.EnqueueAsync
  // src/Bakery.Notifications/
  public sealed record OrderConfirmationEmail(Guid OrderId, string To, string Name, string Code, DateOnly Date, TimeOnly Slot,
      IReadOnlyList<EmailLine> Lines, int TotalCents, string CancelUrl);
  public sealed class NotificationsService { public Task EnqueueAsync(OrderConfirmationEmail email, CancellationToken ct); } // public module API, idempotent on OrderId
  public sealed class EmailSender : BackgroundService { } // backoff 1m, 5m, 15m, 1h, then hourly until 24 h
  public interface IEmailTransport { Task SendAsync(MimeMessage message, CancellationToken ct); } // seam: SMTP vs test double
  // Ordering public module API, called by Notifications on final failure:
  public sealed class EmailStatusUpdater { public Task MarkEmailFailedAsync(Guid orderId, CancellationToken ct); }
  ```
- **Where:** `src/Bakery.Ordering/Outbox/`, `src/Bakery.Notifications/{NotificationsService.cs, EmailSender.cs, SmtpEmailTransport.cs, Templates/}`.
- **Call flow:** `OutboxDispatcher → NotificationsService.EnqueueAsync → notifications.emails row → EmailSender → IEmailTransport.SendAsync → success: sent_at | 24 h failure: EmailStatusUpdater.MarkEmailFailedAsync`.
- **Seams:** `IEmailTransport`, because the integration tests swap SMTP for a local SMTP test container and unit tests need a failing transport.

### Slice 5: cancel from the email link (AC-009)
- **Types and signatures:**
  ```csharp
  // src/Bakery.Ordering/Cancelling/
  public sealed record CancelPreviewDto(bool CanCancel, DateTimeOffset Cutoff, ConfirmationDto Order);
  public sealed class CancelOrderHandler {
      public Task<Result<CancelPreviewDto>> PreviewAsync(string token, CancellationToken ct);
      public Task<Result<Unit>> CancelAsync(string token, CancellationToken ct); } // frees the slot counter in the same transaction
  public static class LinkToken { public static (string Token, byte[] Hash) New(); public static byte[] Hash(string token); } // 32 random bytes, SHA-256 stored
  ```
- **Where:** `src/Bakery.Ordering/Cancelling/`; `web/src/routes/(customer)/cancel/+page.server.ts`.
- **Call flow:** `POST /api/cancel → CancelOrderHandler.CancelAsync → find by token hash → cutoff check → status Cancelled + booked-1 → NOTIFY → COMMIT`.
- **Seams:** none.

### Slice 6: counter list, search and live updates; staff sign-in (AC-010, AC-011, AC-012, AC-016, QS-002, QS-005)
- **Types and signatures:**
  ```csharp
  // src/Bakery.Ordering/Counter/
  public sealed record CounterOrderDto(Guid Id, string Name, string Code, IReadOnlyList<string> Items, int TotalCents, OrderStatus Status, DateTimeOffset? MarkedAt);
  public sealed record CounterSlotDto(TimeOnly Start, bool IsNext, IReadOnlyList<CounterOrderDto> Orders);
  public sealed class CounterQueries { public Task<IReadOnlyList<CounterSlotDto>> TodayAsync(string? search, OrderStatus status, CancellationToken ct); }
  // src/Bakery.Ordering/Live/
  public sealed class LiveTickets { public string Issue(string subject); public bool TryRedeem(string ticket, out string subject); } // in-memory, single use, 30 s
  public sealed class LiveHub : BackgroundService { } // LISTEN orders_changed; fans out to sockets; closes a subject's sockets on revoke
  ```
  ```ts
  // web/src/routes/counter/+page.server.ts: load → GET /counter/orders; actions: search
  // web/src/lib/live.svelte.ts
  export function liveOrders(onChange: () => void): { status: 'live' | 'offline'; lastUpdate: Date | null }; // reconnect with backoff; offline after 5 s without heartbeat
  ```
- **Where:** `src/Bakery.Ordering/{Counter,Live}/`; `web/src/routes/counter/`, `web/src/lib/live.svelte.ts`.
- **Call flow:** `tablet → GET /counter/live-ticket (web) → GET /api/live/ticket → open wss /live?ticket → LiveHub` · `orders_changed → invalidate('counter:orders') → load refetches`. The server sends a heartbeat every 2 s so the tablet can show offline within 5 s (QS-005).
- **Seams:** none new.

### Slice 7: mark collected, undo and no-shows (AC-013, AC-014, AC-015, QS-003)
- **Types and signatures:**
  ```csharp
  public sealed class CounterCommands {
      public Task<Result<CounterOrderDto>> CollectAsync(Guid orderId, CancellationToken ct);
      public Task<Result<CounterOrderDto>> NoShowAsync(Guid orderId, CancellationToken ct);
      public Task<Result<int>> NoShowPassedAsync(DateOnly date, CancellationToken ct);
      public Task<Result<CounterOrderDto>> UndoAsync(Guid orderId, CancellationToken ct); } // only today's marks
  ```
- **Where:** `src/Bakery.Ordering/Counter/CounterCommands.cs`; `web/src/routes/counter/+page.server.ts` actions `collect`, `noShow`, `noShowPassed`, `undo` (progressive enhancement with `use:enhance`; a failed save keeps the row unmarked, QS-005).
- **Call flow:** `form ?/collect → POST /api/counter/orders/{id}/collect → CounterCommands.CollectAsync → UPDATE … WHERE status='reserved' → NOTIFY → 200`.
- **Seams:** none.

### Slice 8: owner orders list, closed-date contacts, staff revoke (AC-008 flag view, AC-024 contacts, AC-025)
- **Types and signatures:**
  ```csharp
  public sealed class AdminOrderQueries { public Task<IReadOnlyList<AdminOrderDto>> SearchAsync(string? q, CancellationToken ct);
      public Task<IReadOnlyList<AdminOrderDto>> ReservedOnAsync(DateOnly date, CancellationToken ct); } // closed-date contacts
  // src/Bakery.Staff/
  public sealed class StaffSessions { public Task<Result<int>> RevokeAllAsync(CancellationToken ct); }
  public interface IIdentityAdmin { Task<int> LogoutUserAsync(string username, CancellationToken ct); } // seam: Keycloak admin REST vs test double
  ```
  ```ts
  // web/src/lib/server/sessions.ts
  export async function revokeAllFor(sub: string): Promise<number>; // deletes BFF sessions for the shop user
  ```
- **Where:** `src/Bakery.Ordering/Admin/`, `src/Bakery.Staff/`, `web/src/routes/admin/{orders,staff}/`, `web/src/lib/server/sessions.ts`.
- **Call flow:** `form ?/revoke → sessions.revokeAllFor(shopSub) → POST /api/admin/staff-sessions/revoke → StaffSessions.RevokeAllAsync → IIdentityAdmin.LogoutUserAsync + LiveHub closes the user's sockets`.
- **Seams:** `IIdentityAdmin`, the boundary to Keycloak's admin API.

### Slice 9: erasure and retention (AC-030, AC-031)
- **Types and signatures:**
  ```csharp
  public sealed record EraseRequest(string? OrderCode, string? Email, string? Phone);
  public sealed class PersonalDataEraser { public Task<Result<int>> EraseAsync(EraseRequest req, CancellationToken ct); } // name/email/phone → null, erased_at set
  public sealed class RetentionJob : BackgroundService { } // daily 03:00 bakery time; pickup date < today − 30 days
  ```
- **Where:** `src/Bakery.Ordering/Privacy/`; `web/src/routes/admin/orders/` action `erase`.
- **Call flow:** `RetentionJob → PersonalDataEraser.EraseOlderThanAsync(today − 30) → UPDATE … SET name=NULL, email=NULL, phone=NULL, erased_at=now`. Notifications also clears its copy of the address in the same job (its own table, called through `NotificationsService.ForgetAsync(orderIds)`).
- **Seams:** none.

## Data model and migrations
All tables in database `bakery`, one schema per module. Times as `timestamptz` (UTC);
pickup date and slot as `date` + `time` in bakery local time.

- `catalog.products` (id uuid pk, name, description, price_cents int, max_per_order int, on_sale bool, updated_at)
- `scheduling.week_hours` (day smallint pk, opens time null, closes time null)
- `scheduling.config` (id = 1, slot_minutes, capacity_per_slot, cutoff_day_before time)
- `scheduling.closed_dates` (date pk, note)
- `settings.bakery` (id = 1, name, address, phone, sender_email, time_zone, date_format, time_format, price_format, privacy_notice)
- `ordering.orders` (id uuid pk, code char(4), pickup_date date, slot_start time, status, name null, email null, phone null,
  total_cents, confirmation_token_hash bytea, cancel_token_hash bytea, email_status (pending/sent/failed), marked_at, erased_at, created_at)
  · unique (pickup_date, code) · index (pickup_date, slot_start, status) · index (email), index (phone) for erasure lookups
- `ordering.order_lines` (order_id fk, line_no, product_id, product_name, unit_price_cents, quantity)
- `ordering.slot_counters` (pickup_date, slot_start, booked int ≥ 0) pk (pickup_date, slot_start)
- `ordering.outbox` (id, type, payload jsonb, created_at, dispatched_at null)
- `notifications.emails` (id, order_id unique, to_address null, payload jsonb, attempts, next_attempt_at, sent_at, failed_at)

Migration plan: this is the first release, so each slice adds its tables (expand only).
Later changes follow expand → migrate → contract: add nullable column or new table,
backfill in the migrator, switch reads in the next release, drop in the one after.
The `migrator` container runs before `api` starts (`depends_on: service_completed_successfully`).

## Security
- Deny by default: a fallback authorization policy requires an authenticated user;
  each endpoint names its permission. Anonymous endpoints carry `AllowAnonymous`
  with a comment (public menu, slots, placing and viewing/cancelling an order by token).
- Keycloak realm `bakery`: users `owner` (all `admin.*` + `counter.*`) and `shop`
  (`counter.*`). Roles map to permissions in a Keycloak client scope; the API reads the
  `permissions` claim. Brute-force detection on, 5 failures, 15 min lockout (QS-006).
  The shop user's SSO session max is 30 days (AC-016); the owner's is 8 hours with a
  30-minute idle timeout (Q3).
- BFF: authorization-code + PKCE; access and refresh tokens stay in the BFF's
  server-side session store, schema `web_sessions` in the `bakery` database (Q4); the browser gets an HttpOnly,
  Secure, SameSite=Lax cookie. CSRF: SvelteKit's origin check for form actions.
- Rule exception: self-hosting Keycloak is an identity server we run, which the
  security rules forbid; the repo owner accepted it as an exception (Q8, ADR 0002). The WebSocket ticket in ADR 0004 is a short-lived random value the
  API keeps in memory, not a credential the API mints for clients to keep.
- Order access by token: the confirmation and cancel links carry 32-byte random tokens;
  only SHA-256 hashes are stored. A wrong token returns the same `not_found` as a
  missing order.
- Rate limiting (ASP.NET Core `RateLimiter`) on `POST /orders` and `/cancel`: 10 per
  10 minutes per IP (Q2).

| Threat (STRIDE) | Where | Mitigation | Test |
|---|---|---|---|
| Spoofing: guessing the shop or owner password | Keycloak login | Brute-force lockout 5 / 15 min (QS-006) | e2e: 6th attempt refused |
| Spoofing: guessing a cancel or confirmation link | `/cancel`, `/orders/{id}/confirmation` | 256-bit random token, hash compare, same error for wrong and missing | integration: wrong token → `not_found` |
| Tampering: client sends its own price or a hidden product | `POST /orders` | Server reads price and on-sale from Catalog; client sends only ids and quantities | unit + integration |
| Tampering: overbooking a slot by racing | `POST /orders` | Conditional counter update in the transaction (ADR 0005) | integration: 20 parallel orders for 1 place → 1 succeeds |
| Repudiation: who marked an order | counter actions | Shared account by spec; `marked_at` stored, structured log `OrderMarked {OrderId} {Status}` | integration |
| Information disclosure: personal data in logs or errors | everywhere | Logs carry order id and code only; problem details never echo input | unit on log templates; review |
| Information disclosure: shop account reads admin data | `/api/admin/*` | Permission policies; shop has no `admin.*` | integration: shop token → 403 (AC-016, AC-023) |
| Information disclosure: tokens in the browser | BFF | Tokens stay server-side; HttpOnly cookie | e2e: no token in `document.cookie`/storage |
| Denial of service: order spam fills slots | `POST /orders` | Rate limit per IP (Q2); Caddy request size limit | integration |
| Elevation: WebSocket opened without auth | `/live` | Single-use 30 s ticket issued only to `counter.read` | integration: no or reused ticket → 401 |
| Elevation: revoked tablet keeps access | sessions | BFF session rows deleted + Keycloak logout + live sockets closed (AC-025) | integration |

## Observability
- Traces: ASP.NET Core, HttpClient, Npgsql instrumentation; spans `PlaceOrder`,
  `SendEmail`, `DispatchOutbox`, `Retention`. BFF: OpenTelemetry Node SDK for server
  loads and actions, propagating `traceparent` to the API.
- Metrics: `orders_placed_total`, `orders_rejected_total{reason}`, `emails_failed_total`,
  `live_connections`, request duration histograms (QS-001, QS-003).
- Logs: JSON console, message templates, one event per business event
  (`OrderPlaced`, `OrderCancelled`, `OrderMarked`, `EmailSendFailed`, `PersonalDataErased`).
  No personal data.
- Export: none for now (Q5). The OTLP exporter is enabled only when `OTEL_EXPORTER_OTLP_ENDPOINT` is set. No alerts.

## Accessibility
- WCAG 2.2 AA on every page (spec QS-007 requires it on the customer site; the UI
  brief and the web rules extend it to counter and admin).
- Day and time pickers are radio groups (`role=radiogroup`, arrow keys), full and
  closed options are `aria-disabled` with their reason in the accessible name.
- Form errors: summary with links to fields, `aria-describedby` per field, focus moves
  to the summary on a failed submit.
- Counter: live updates announce through a polite `aria-live` region ("2 new orders");
  marking an order announces the result and the Undo.
- Steppers: buttons labelled with the product name; quantity is an `output`.
- Type sizes in rem from the tokens, so 200 % text reflows (approved states).
- `prefers-reduced-motion`: no motion is planned.

## UI implementation
- Tokens: `tools/tokens.py docs/ui/tokens.json --css web/src/lib/styles/tokens.css
  --mockup-css docs/ui/tokens.css --check`; CI runs it with `--verify`.
- Headless primitives for dialog, radio group and toast: Bits UI (proposed, see
  Dependencies), wrapped in `web/src/lib/components/ui/`.
- Visual tests: Playwright `toHaveScreenshot`, tagged `@visual`, at 390, 768 and 1440,
  light only, one test per approved state. They screenshot a component harness
  (`web/visual/`, its own Vite config, not part of the app build) that renders each screen's
  Svelte components with fixture data: no backend, no login (repo owner, 2026-12-04). Routes,
  load functions and form actions are covered by unit, integration and e2e tests. Baselines render only in the pinned
  visual-test container from `/repo-setup`, and `/build` records them only after
  `ui-judge` finds no BLOCKING difference from `docs/ui/screens/states/`.

| Slice | Approved screen states (`docs/ui/screens/states/`) |
|---|---|
| 1 | admin-01, admin-02, admin-03, admin-11, admin-13 |
| 2 | admin-04, admin-05 (dates only), admin-09 |
| 3 | order-01 … order-10, confirmation-01 … 04 |
| 4 | email-01 … 06 (rendered email HTML), admin-07 flag |
| 5 | cancel-01 … 06 |
| 6 | sign-in-01 … 10, counter-01 … 04, counter-12, counter-13 |
| 7 | counter-05 … 11 |
| 8 | admin-05 contacts, admin-06, admin-07, admin-10, admin-12 |
| 9 | admin-08 |

## Dependencies (proposed; each gets the full proposal block in `/build` before adding)
- .NET: Npgsql.EntityFrameworkCore.PostgreSQL, MailKit, Microsoft.AspNetCore.Authentication.JwtBearer,
  Microsoft.AspNetCore.OpenApi, OpenTelemetry.Extensions.Hosting + instrumentation packages,
  AspNetCore.HealthChecks.NpgSql; tests: xunit, Shouldly, Testcontainers.PostgreSql, Microsoft.AspNetCore.Mvc.Testing.
- web: SvelteKit + adapter-node, Tailwind CSS v4, Zod, openapi-fetch + openapi-typescript,
  openid-client, Bits UI, @opentelemetry/sdk-node; tests: Vitest, @testing-library/svelte, @playwright/test.
- Images: postgres, quay.io/keycloak/keycloak (Apache-2.0, 26.8.2), caddy, dotnet aspnet runtime, node. Pinned by digest at build.

## Rollout and rollback
- First release: no flags. Deploy order: `postgres` → `keycloak` (realm import) →
  `migrator` → `api` → `web` → `caddy`.
- Later releases: migrations are expand-only in the release that needs them, so the
  previous `api` image runs against the new schema. Rollback = redeploy the previous
  `api` and `web` image digests; never roll a migration down. Contract steps ship only
  after the release that stopped using the old shape has been stable.
- Backups: none for now (Q6, accepted risk).

## Traceability
| AC / QS | Component(s) | Test level |
|---|---|---|
| AC-001 | Catalog `ListAsync`, order page | integration, e2e |
| AC-002 | Scheduling `GetSlotPlanAsync`, `BookingWindow`, Ordering `SlotCounters` | unit, integration, e2e |
| AC-003 | `PlaceOrderHandler`, confirmation page | integration, e2e |
| AC-004 | `slot_counters` conditional update | integration (parallel) |
| AC-005 | `BookingWindow`, `PlaceOrderHandler` | unit, integration |
| AC-006 | Zod `placeOrder`, `PlaceOrderHandler` validation | unit, e2e |
| AC-007 | Outbox, `NotificationsService`, `EmailSender` | integration (SMTP test container) |
| AC-008 | `EmailSender` backoff, `EmailStatusUpdater`, admin orders | unit, integration |
| AC-009 | `CancelOrderHandler`, `LinkToken` | unit, integration, e2e |
| AC-010 | `CounterQueries` | integration, e2e |
| AC-011 | `LiveHub`, `liveOrders` | integration, e2e |
| AC-012 | `CounterQueries` search | integration |
| AC-013, AC-014, AC-015 | `CounterCommands` | integration, e2e |
| AC-016 | Keycloak realm (30-day SSO max), permission policies | integration, e2e |
| AC-020, AC-027 | `CatalogService`, `PriceParser` | unit, integration, e2e |
| AC-021, AC-022 | `ScheduleService`, `SlotCounters` | unit, integration |
| AC-023 | permission policies | integration |
| AC-024 | `ScheduleService.CloseDateAsync`, `AdminOrderQueries.ReservedOnAsync` | integration, e2e |
| AC-025 | `StaffSessions`, `sessions.revokeAllFor`, `LiveHub` | integration |
| AC-026 | `SettingsService`, BFF formatting | unit, integration |
| AC-028 | `SettingsService.SaveAsync` + Ordering `HasFutureReservedAsync` | integration |
| AC-030 | `PersonalDataEraser` | integration |
| AC-031 | `RetentionJob` | integration (TimeProvider) |
| QS-001 | `POST /orders` | load test (k6 or similar, TBD at /test) |
| QS-002 | `LiveHub`, `liveOrders` | e2e timing |
| QS-003 | `CounterCommands` | integration timing |
| QS-004 | deployment on one host (Q1) | not testable in CI; operational |
| QS-005 | `liveOrders` heartbeat, failed-save UI | e2e (network cut) |
| QS-006 | Keycloak brute-force config | e2e |
| QS-007 | all customer pages | axe in Playwright e2e + manual screen reader pass |

## Build plan
0. **Walking skeleton:** solution, modules registered, migrator, Compose, Caddy, Keycloak realm, BFF login, health, token pipeline, CI gates · tests: health integration, login e2e. Then re-run `/repo-setup`.
1. **Owner manages bread** (AC-020, AC-023, AC-027) · unit `PriceParser`; integration CRUD + 403 for shop; e2e + `@visual`.
2. **Hours, slots, closed dates, bakery details** (AC-021, AC-022, AC-024 dates, AC-026; AC-028 lands in slice 3, once orders exist) · unit `BookingWindow`; integration; e2e + `@visual`.
3. **Customer places an order** (AC-001–AC-006, AC-028, QS-001, QS-007) · unit validation; integration incl. parallel capacity; e2e + axe + `@visual`.
4. **Confirmation email** (AC-007, AC-008) · unit backoff; integration with SMTP test container; `@visual` email HTML.
5. **Cancel by link** (AC-009) · unit `LinkToken`; integration cutoff; e2e + `@visual`.
6. **Counter list, search, live updates, staff sign-in** (AC-010–AC-012, AC-016, QS-002, QS-005) · integration `LiveHub`; e2e timing + offline; `@visual`.
7. **Mark collected, undo, no-shows** (AC-013–AC-015, QS-003) · integration; e2e; `@visual`.
8. **Owner orders, closed-date contacts, revoke staff** (AC-008 view, AC-024, AC-025) · integration with `IIdentityAdmin` double + one against Keycloak container; e2e; `@visual`.
9. **Erasure and retention** (AC-030, AC-031) · integration with `TimeProvider`; e2e erase.

## Open questions
None. Answers recorded 2026-12-01 under "Decisions from review".

## Decisions from review (2026-12-01)
| # | Question | Answer |
|---|---|---|
| Q1 | One host for QS-004 (99.9 % in opening hours)? | One host is acceptable. Accepted risk: a host failure takes the service down until it's restored. |
| Q2 | Anonymous rate limits | 10 requests per 10 minutes per IP on `POST /orders` and `POST /cancel`. |
| Q3 | Owner session length | 8-hour maximum, ending after 30 minutes idle (Keycloak `owner` settings). |
| Q4 | BFF session store | Own schema `web_sessions` in the `bakery` database, owned by the BFF only. |
| Q5 | Telemetry destination | None for now: no exporter configured. Instrumentation stays so log lines carry the trace id; OTLP export is turned on later by setting an endpoint. No alerts. |
| Q6 | Backups | Not implemented for now. Accepted risk: losing the host or disk loses orders and settings. |
| Q7 | Time-zone change with future orders | Blocked while reserved orders exist on future dates (spec AC-028). |
| Q8 | Self-hosted Keycloak vs "never host our own identity server" | Keep self-hosted Keycloak; the repo owner accepts it as an exception to that rule (ADR 0002). |
| Q9 | QS-006 lockout per account and IP, but Keycloak locks per account | Per account only (spec QS-006 changed 2026-12-01). Accepted risk: deliberate lockout of the shared shop account. |
