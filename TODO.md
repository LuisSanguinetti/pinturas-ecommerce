# TODO — Full code audit (2026-07-05)

Audit of backend (.NET 8), admin (Angular 19), storefront (Next 16), CI and infra.
Ordered by severity. File references point at the offending code. Items marked
**[BUG]** were verified against the code, not guessed.

## 📌 Progress (applied 2026-07-05, branch `user/storefront`)

**Fixed:** #1 (transaction + reservation compensation), #2 (UnitOfWork transaction),
#3 (stale PaymentPending expiry in `CleanupService`), #4 (DeliveryMethod/phone/
address on Order + checkout form + admin display; shipping *costs/zones* still a
client decision), #5 (rate limiter: global per-IP + tight `auth` policy), #6 (safe
ProblemDetails), #8 (emails normalized lowercase), #9 (change-password endpoint —
UI still pending), #10 (forwarded headers), #11 (storefront security headers — full
nonce CSP deferred; admin headers must be set at the host), #12 (anonymous-cart
purge + `Cart.CreatedAt`), #13 (my-orders page), #14 (sitemap + robots), #15
(section/search pagination), #16 (product search API + page), #17 (`MinPrice` /
"desde $X" cards), #21 (`dotnet format` in CI), #22 (Dependabot), #24 (Docker
non-root `USER app`), #25 (`docker-compose.yml`).

**Still open:** #7 (httpOnly-cookie session migration — headers added as partial
mitigation), #18 (admin/storefront language mismatch), #19 (importer row cap),
#20 (audit IP/correlation id), #23 (health detail), #26–#29 (frontend/e2e/
integration tests, enum 400s), #30 (`render.yaml`), #31 (legal pages), and
everything in "Deferred by decision".

---

## 🔴 Critical — fix before real users

### 1. [BUG] Checkout leaks stock reservations on partial failure
`Backend.BusinessLogic/Orders/OrderService.cs` → `CheckoutAsync` reserves stock
**per item, committing each reservation immediately** (`ReserveStockAsync` does its
own `SaveChangesAsync`). If a later item fails (insufficient stock, missing
variant), the earlier reservations are **never released** — that stock is locked
forever with no order behind it.
- Fix: wrap the whole checkout in a DB transaction (EF `Database.BeginTransactionAsync`
  + Npgsql execution strategy), or track reserved lines and compensate on failure.

### 2. [BUG] Checkout is not atomic (multiple SaveChanges, no transaction)
Same method: reserve → save order+items → save state transition → save payment are
**4+ separate commits**. A crash mid-way leaves inconsistent state (order without
payment row, reserved stock without order).
- Fix: one transaction around the whole flow. Same fix as #1.

### 3. Reserved stock never expires for abandoned orders
An order stuck in `PaymentPending` (customer closes the tab — which is **every**
order today, since payments are stubbed) keeps its stock reserved **forever**.
Only `Cancelled`/`PaymentFailed` release it.
- Fix: background job (like `SessionCleanupService`) that cancels orders in
  `PaymentPending` older than N hours and releases their reservations.

### 4. Orders have no shipping/contact data — they can't be fulfilled
`Backend.Domain/Entities/Order.cs` has **no address, phone, or delivery method**.
The store owner receives an order and has no way to know where to send it or how
to contact the buyer (Customer only has email).
- Fix: add shipping address + phone (+ pickup/delivery choice) to checkout,
  Order entity, migration, storefront checkout form, and admin order detail.
- Also requires the business decision: shipping zones/costs (see client questions).

### 5. No rate limiting / brute-force protection anywhere
`POST /api/auth/login` (also used by the **admin**) can be brute-forced without
limit; `POST /api/auth/register` allows unlimited bot signups; anonymous
`GET /api/cart` creates a DB row per call (cheap DB-flooding vector).
- Fix: ASP.NET Core built-in `AddRateLimiter` — tight policy on `/api/auth/*`,
  moderate global policy. Consider account lockout after N failed logins.

### 6. ProblemDetails leaks internal exception details to clients
`Backend.WebApi/Filters/GlobalExceptionFilter.cs` returns
`context.Exception.Message` as `detail` and the exception **type name** as `title`
for *any* unhandled exception — during live testing an Npgsql connection error was
returned verbatim to the browser. DB/infra messages are information disclosure.
- Fix: only pass through messages for the known/intentional exception types
  (KeyNotFound/InvalidOperation/Argument/Unauthorized); return a generic message +
  correlation id for everything else (the real detail is already in the server log).

---

## 🟠 High

### 7. Session tokens stored in localStorage (admin + storefront)
`admin/src/app/core/services/auth.service.ts`, `storefront/app/providers/StoreProvider.tsx`.
Any XSS = full session theft. Industry standard is **httpOnly, Secure, SameSite
cookies** for session tokens.
- Fix (pragmatic path): keep header-token scheme but add strict CSP to both
  frontends; ideal path: move session issuance to httpOnly cookies + CSRF token.

### 8. [BUG] Email comparison is case-sensitive
`AuthService` uses `c.Email == email` (Postgres = case-sensitive).
`User@x.com` and `user@x.com` are **different accounts**; users who registered
with a capital letter can't log in typing lowercase.
- Fix: normalize email to lowercase on register **and** login (or use Postgres
  `citext`). Add a migration to normalize existing rows.

### 9. No password change / reset flow
The seed admin's env-var password can never be rotated in-app (noted earlier),
and customers who forget passwords are permanently locked out.
- Fix: `POST /api/auth/change-password` (authenticated) now; email-based reset
  later (needs an email provider — ask client).

### 10. Missing forwarded-headers handling for Render
`Program.cs` has no `UseForwardedHeaders`. Behind Render's proxy the app sees
HTTP, so `UseHttpsRedirection` can loop and any future IP logging records the
proxy IP.
- Fix: configure `ForwardedHeadersOptions` (XForwardedProto/For) before redirect
  middleware.

### 11. No security headers / CSP on either frontend
No `Content-Security-Policy`, `X-Frame-Options`, `X-Content-Type-Options`,
`Referrer-Policy` on storefront (next.config headers) or admin (host config).
Directly amplifies #7.

### 12. Anonymous carts accumulate forever
Every anonymous visit that touches the cart creates a `Cart` row; there is no
cleanup job (sessions have one, carts don't).
- Fix: extend the cleanup background service to delete empty/stale anonymous carts.

---

## 🟡 Medium

13. **No storefront "my orders" page** — backend `GET /api/orders/mine` exists but
    a logged-in customer has no UI to see their order status. (`storefront/app/…`)
14. **No sitemap.xml / robots.txt** — CLAUDE.md explicitly requires a sitemap for
    SEO; neither exists. Add Next `app/sitemap.ts` + `app/robots.ts` (products +
    sections), plus JSON-LD `Product` structured data on product pages.
15. **Storefront section pages have no pagination** — fixed first 24 products, no
    pager (`app/[section]/page.tsx`). Backend already paginates; add page controls.
16. **No product search** — neither API (`name ILIKE` filter) nor UI. Basic
    expectation for a store.
17. **ProductCard price can be wrong** — shows `basePrice` even when every variant
    has a `priceOverride` (`storefront/app/components/ProductCard.tsx`). Show
    "desde $X" using the cheapest variant, or expose a min-price on the API.
18. **Language inconsistency** — storefront is Spanish, admin is English. The
    client's staff will use the admin; decide one language (probably Spanish).
19. **Importer has no row/size guard** — `CsvProductImportParser` reads unbounded
    rows (Kestrel's 30 MB default is the only cap). Add a sane row limit + clear
    error.
20. **Audit log has no IP / correlation id** — fine baseline, but actor IP and a
    request id materially improve accountability (needs #10 first).
21. **`dotnet format` not enforced in CI** — CLAUDE.md names it as the formatter;
    add `dotnet format --verify-no-changes` to `build-backend.yml`.
22. **No dependency/security scanning in CI** — add Dependabot config (nuget, npm
    x2, github-actions) and optionally CodeQL. Free on GitHub.
23. **Health endpoint is fully public** — `/api/health` reveals DB up/down to
    anyone. Acceptable, but consider limiting detail to authenticated/platform use.

---

## 🟢 Low / polish

24. **Dockerfile runs as root** — add a non-root `USER app` (the aspnet base image
    ships one) in `code/backend/Dockerfile`.
25. **No `docker-compose.yml`** for local dev (Postgres + API + both frontends) —
    every live test here hand-rolled `docker run`; compose would make local setup
    one command.
26. **No admin/storefront unit or e2e tests** — backend has 51; frontends have 0.
    Industry standard: at least a couple of Playwright e2e smoke tests (browse →
    cart → checkout) and service-level specs for the admin. CI admin job is
    build-only for this reason.
27. **No integration tests for auth filters** — 401/403 behavior verified manually,
    not by automated `WebApplicationFactory` tests.
28. **Enum requests not validated** — e.g. `UpdateOrderStatusRequest` accepts any
    int (state machine rejects it downstream with 409 — works, but a 400 with a
    clear message is nicer).
29. **Session lifetime fixed at 12 h, no sliding renewal** — fine, just document.
30. **Render deploy configs absent** — no `render.yaml` blueprint; deployment is
    currently undocumented click-ops. Writing one pins the architecture (3 services
    + Postgres) and the required env vars.
31. **Legal pages missing** — terms, privacy (Ley 18.331 requires a privacy
    notice once you store customer data), returns policy. Content must come from
    the client; pages/routes can be stubbed now.

---

## ⏸️ Deferred by decision (do not build until unblocked — see README / CLAUDE.md)

- **Payments (Mercado Pago/dLocal)** — stub; blocked on merchant account+credentials.
  When built: webhook **signature verification**, idempotent webhook handling,
  amount revalidation server-side.
- **CFE invoicing (MVD Factura)** — stub; blocked on provider API confirmation.
- **Importer real column mapping** — blocked on a sample export.
- **Image uploads (R2/S3)** — blocked on bucket; then switch storefront to
  `next/image` with `remotePatterns` locked to that host.
- **Per-customer analytics** — explicitly deferred by owner (CLAUDE.md); has
  Ley 18.331 implications. **Sales analytics** (revenue, best-sellers, per-section)
  is unblocked and high value whenever wanted.

---

## ✅ Verified good (for the record)

- Passwords: ASP.NET Identity PBKDF2 hasher, never logged; register enforces min length.
- Overselling guard: Postgres `xmin` optimistic concurrency + retry, covered by tests.
- AuthZ split: public reads vs `[AuthorizeSession]` vs admin filter — verified 401/403 live.
- Cart item ownership checked (can't mutate another cart's items); checkout verifies cart owner.
- Prod seeding fail-fast on placeholder password; secrets via env vars; Swagger dev-only.
- Money handled as `decimal`; IVA/IMESI math covered by tests (assumption documented).
- Request logging excludes headers/bodies; audit trail excludes payloads/tokens.
- CORS restricted to configured origins. Migrations + auto-migrate verified on real Postgres.
- 51 backend tests green; admin + storefront build clean; all storefront routes SSR (ƒ).

## Suggested attack order

1. #1–#3 (one PR: transactional checkout + reservation expiry job)
2. #4 (shipping data — needs 1 client answer on delivery options)
3. #5, #6, #10, #11 (hardening PR: rate limit, safe ProblemDetails, forwarded headers, headers/CSP)
4. #8, #9 (auth fixes)
5. #13–#17 (storefront completeness: my-orders, sitemap, pagination, search, price display)
6. CI/infra: #21, #22, #24, #25, #30
