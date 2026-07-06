# TODO — Code audit v2 (2026-07-05, post-fix re-audit)

Second full audit after applying the v1 fixes on `user/storefront`. Everything
below was **verified against the current code**, not guessed. Items from v1 that
are done are compressed into the "Fixed in v1 round" section at the bottom.

---

## 🔴 New findings (introduced or surfaced since v1)

### N1. [BUG] Admins get 403 opening any order's detail
`Backend.WebApi/Controllers/OrdersController.cs` → `GetById` / `ListItems` return
`Forbid()` whenever the caller isn't the order's **owner** — including admins.
Result: the admin panel's orders **list** works (admin-gated `GET /api/orders`),
but clicking **Open → order detail is a 403** for every customer order. The admin
literally cannot see what to fulfil. Never caught because the admin-detail e2e ran
before real customer orders existed.
- Fix: allow access when the actor is an admin (e.g. check role in the endpoint,
  or add an admin-gated `GET /api/orders/{id}` variant). Add an integration test.

### N2. Payment seam is missing the redirect URL + webhook (see readiness below)
`PaymentInitiationResult(Provider, ProviderReference)` has **no checkout URL**.
Mercado Pago Checkout Pro returns an `init_point` URL the storefront must redirect
to; dLocal likewise. Today checkout can't hand the shopper to any payment page even
once credentials exist, and there is **no webhook endpoint** to receive the
payment result. The interface swap alone won't be enough — the contract needs:
- `CheckoutUrl` (nullable in the stub) flowing through `OrderResponse` so the
  storefront can redirect when present;
- a `POST /api/payments/webhook` route (per provider) with signature verification
  + idempotent handling that drives `ConfirmPaymentAsync`.

### N3. Stale-order cancel leaves the Payment row `Pending`
`OrderService.CancelStalePaymentPendingAsync` transitions the order to `Cancelled`
and releases stock, but never marks the associated `Payment` row `Rejected` —
orphaned "Pending" payments accumulate. Cosmetic-to-medium; fix alongside N2.

### N4. X-Forwarded-For is trusted from any source
`Program.cs` clears `KnownNetworks`/`KnownProxies` (standard for PaaS). Safe **only
if** the API is never directly reachable (on Render it isn't). Document as an ops
constraint: if hosting changes, restrict trusted proxies or client IPs (rate-limit
partitions, future audit IPs) become spoofable.

### N5. Sitemap caps at 100 products
`app/sitemap.ts` fetches one page (`pageSize: 100`, the API max). Catalog >100
products silently drops the rest from SEO. Loop pages when the catalog grows.

### N6. Cart merge skips the stock soft-check
`AdoptAnonymousCartAsync` sums quantities without `EnsureStockAvailableAsync`, so a
merged cart can exceed available stock. Checkout still blocks it (authoritative
guard) — shopper just finds out later. Low.

### N7. Change-password doesn't invalidate other sessions
After a password change, existing session tokens keep working for up to 12 h.
Standard practice is to revoke all other sessions on password change.

---

## 🎯 Readiness check: payments + importer (asked explicitly)

### Payments (Mercado Pago / dLocal) — **seam exists; ~70% prepared**
✅ What's there and correctly shaped:
- `IPaymentGatewayService` DI seam — real provider drops in without touching checkout.
- `Payment` entity records provider name, provider reference, status, amount.
- Checkout calls the gateway *inside the atomic flow*; `ConfirmPaymentAsync`
  already drives Paid/PaymentFailed + invoice emission + stock release — exactly
  what a webhook handler needs to call.
- PCI posture correct: nothing ever touches card data; stub clearly labeled.

❌ What's missing before credentials arrive (see N2):
1. `CheckoutUrl` in `PaymentInitiationResult` → `OrderResponse` → storefront redirect.
2. Webhook endpoint + signature-verification + idempotency seam.
3. External reference / idempotency key on payment creation (MP `external_reference`).

**Verdict:** the *swap point* is ready; the *flow around it* needs those three
additions. Doing 1–2 now (with the stub returning `null`/501) would make the MP
integration a one-file change later.

### Importer (MVD Factura) — **well prepared**
✅ `IProductImportParser` is pluggable per format (`Format` key, resolved from a DI
collection — add `XlsxProductImportParser`/`XmlProductImportParser` without touching
the importer), idempotent upsert on product `Code`, dry-run mode, invoicing-fields-
only (never clobbers admin-authored data), admin endpoint + admin UI with preview,
covered by 5+ tests.
❌ Gaps: no row/size cap on the CSV parser (unbounded memory on a huge file);
column mapping is a guess until a real MVD Factura sample arrives (documented).

---

## 🟠 Still open from v1 (unchanged)

- **#7** Session tokens in localStorage → httpOnly-cookie migration (headers added
  as partial mitigation; admin headers must be configured at the host).
- **#18** Language mismatch: storefront Spanish, admin English — pick one.
- **#19** Importer row cap (see readiness above).
- **#20** Audit log lacks actor IP / correlation id.
- **#23** `/api/health` exposes DB status publicly (minor).
- **#26** No frontend unit/e2e tests (admin CI is build-only for this reason);
  recommend Playwright smoke: browse → cart → checkout.
- **#27** No integration tests for auth filters (N1 is exactly the class of bug
  these would catch — raise priority).
- **#28** Invalid enum values in requests return 409 instead of a clean 400.
- **#30** No `render.yaml` deploy blueprint (documents services + env vars).
- **#31** Legal pages: privacy (Ley 18.331), terms, returns — content from client.

## ⏸️ Deferred by decision (blocked on client/provider)
- Mercado Pago/dLocal credentials; MVD Factura CFE integration docs; real importer
  sample export; R2/S3 bucket for images (then `next/image` + full CSP);
  per-customer analytics (owner deferred; Ley 18.331); sales analytics (unblocked,
  high value, just not requested yet); shipping costs/zones business decision.

---

## ✅ Fixed in v1 round (verified live against Postgres)
Transactional checkout (`IUnitOfWork`) + reservation compensation (tested) ·
stale `PaymentPending` expiry job · shipping/contact data end-to-end (form → API →
admin display, 400 without phone) · rate limiting (429s observed) · safe
ProblemDetails · forwarded headers · storefront security headers · email
normalization (wrong-case login verified) · change-password endpoint ·
anonymous-cart purge · my-orders page · sitemap/robots · pagination · search ·
"desde $X" min-price · `dotnet format` in CI · Dependabot · Docker non-root ·
docker-compose. Backend 59/59 tests; admin + storefront build clean.

## Suggested attack order
1. **N1** (admin 403 — breaks fulfilment) + an auth-filter integration test (#27)
2. **N2 + N3** (payment-readiness: CheckoutUrl + webhook seam + payment row on cancel)
3. #19 (importer row cap — small), N6/N7 (small correctness)
4. #26 Playwright smoke suite, #30 render.yaml, #31 legal stubs
