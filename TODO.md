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

---
---

# 🔍 Audit v3 (2026-07-05) — additional findings & upgrades

Third pass over areas the first two audits didn't scrutinize. Appended per
instruction — nothing above was changed. All items verified against the code.

## Errors / correctness

### V3-1. Storefront logout never revokes the session server-side
`storefront/app/providers/StoreProvider.tsx` → `logout()` only clears
localStorage; `client-api.ts` has **no logout call at all**. The session token
stays valid on the server for up to 12 h after "logging out" — on a shared
computer, anything that recovered the token still works. The **admin** does this
correctly (calls `POST /api/auth/logout`); the storefront should too.

### V3-2. No out-of-stock signal anywhere on the storefront
The public variants endpoint (`VariantResponse`) exposes **no stock/availability**,
so the product page lets shoppers pick any variant and only errors after tapping
"Agregar al carrito". Standard e-commerce: expose an `inStock`/available quantity
per variant, disable the button, show "Sin stock". (Expose a boolean or clamped
number, not raw inventory, if you don't want to reveal stock levels.)

### V3-3. Admin can set stock below the reserved quantity
`ProductService.SetStockAsync` writes `QuantityOnHand` blindly — setting 0 while
5 are reserved makes *available* negative and wedges the math until orders
resolve. Validate `quantityOnHand >= QuantityReserved` (or auto-clamp + warn).

### V3-4. Duplicate-key races return 500 instead of 409
`RegisterAsync` and `ProductService.CreateAsync` do check-then-insert; two
concurrent requests with the same email/code slip past the check and die on the
unique index → `DbUpdateException` → generic 500. Catch it and map to the same
409 the non-race path returns. Low likelihood, easy fix.

### V3-5. Startup migrations race under multiple instances
`DbInitializer` runs `MigrateAsync()` on boot. Fine on Render's single instance
today, but two instances deploying concurrently can race the migration. When/if
scaling out: use a Postgres advisory lock around startup migration, or move
migrations to a deploy/release step. Document as an ops constraint meanwhile.

## Upgrades (performance / hygiene)

### V3-6. Importer runs one query per CSV row
`ProductImporter` calls `FindAsync(p => p.Code == …)` per record — a 5,000-row
import issues 5,000 queries. Preload existing products for the file's codes into
a dictionary (one `Contains` query), then upsert in memory. Pairs with the
still-open row cap (#19).

### V3-7. Cleanup jobs delete row-by-row
Session/cart purges load entities and `Remove` them one at a time. EF Core 8 has
`ExecuteDeleteAsync` — one SQL `DELETE` each, no tracking. Same for stale-cart
items.

### V3-8. Search can't use an index
`p.Name.ToLower().Contains(q)` translates to `LOWER(name) LIKE '%q%'` — full scan.
Fine for hundreds of products; if the catalog grows, add a `pg_trgm` GIN index +
`EF.Functions.ILike`. Note for later, not now.

### V3-9. No MaxLength on any string column
Every string (product names, notes, addresses, audit paths) maps to unbounded
`text`. Kestrel's 30 MB body cap is the only limit — a hostile 10 MB "notes" field
persists happily. Add sensible `[MaxLength]`s (e.g. names 200, notes/addresses
1000) + a migration.

### V3-10. Sessions per customer are unbounded
Every login inserts a session row; nothing caps concurrent sessions per customer.
With rate limiting this is slow to abuse, but a cap (e.g. keep newest 10) or
revoke-all-on-password-change (N7) tightens it.

## UX / SEO polish

- **V3-11.** Login/registration always redirects to `/` — someone sent to log in
  from **checkout** loses their place. Redirect back (`?returnTo=`).
- **V3-12.** Header search box is `hidden sm:block` — **mobile users have no
  search at all**. Add it to a mobile menu or below the header.
- **V3-13.** No JSON-LD `Product` structured data / OpenGraph defaults on product
  pages (v1 #14 built sitemap/robots; the structured-data half was dropped).
  Cheap SEO win for Google Shopping/rich results.
- **V3-14.** No `loading.tsx` skeletons — SSR pages block whitely on the API
  round-trip. Add per-route loading states.
- **V3-15.** No password-confirmation field on register; no "show password"
  toggle. Minor friction/typo risk.
- **V3-16.** Admin orders list has no status filter or search; will be unusable
  past a few dozen orders. (API already paginates — add `status` filter param.)
- **V3-17.** No transactional emails at all (order confirmation, password reset —
  the latter blocks #9's full version). Needs an email provider decision
  (e.g. Resend/SES) → client question; then an `IEmailService` seam like payments.

## CI / infra

- **V3-18.** No CodeQL workflow (Dependabot covers packages, not your code).
  GitHub's default CodeQL setup is one click / ~20 lines for C# + JS/TS.
- **V3-19.** Workflows lack `concurrency` groups — pushing twice runs duplicate
  builds; add cancel-in-progress per ref.
- **V3-20.** `docker-compose.yml` `api` service has no healthcheck (db does).

## Dead code

- **V3-21.** `variantPrice()` in `storefront/app/lib/api.ts` is exported and never
  used (AddToCart computes inline); the `export type { Cart }` re-export there is
  also unused. Delete both.

## Suggested order for this batch
1. V3-1 (logout revocation — small, real security hygiene)
2. V3-2 + V3-3 (stock visibility pair: expose availability, guard SetStock)
3. V3-4, V3-6, V3-9 (correctness/hygiene trio in one backend PR)
4. V3-11/12/13 (storefront UX/SEO), V3-16 (admin filter)
5. V3-18/19 (CI), V3-17 (needs client's email-provider answer first)

---

## 📌 Progress (applied 2026-07-05, second fix round, branch `user/storefront`)

**Fixed from v2:** N1 (admins can now open any order — owner-or-admin check),
N2 (payment seam reshaped: `PaymentInitiationResult.CheckoutUrl` →
`Payment.CheckoutUrl` column → `OrderResponse.PaymentUrl` → storefront redirects
when present; `POST /api/payments/webhook` added — parses/verifies via
`IPaymentGatewayService.ParseWebhookAsync`, idempotent on replays, 501 while the
stub is active), N3 (stale-cancel now marks the Payment row `Rejected`), N7
(password change revokes all sessions), **#19** (importer row cap, 20k).

**Fixed from v3:** V3-1 (storefront logout revokes server-side), V3-2 (variants
expose `inStock`; storefront disables "Agregar" + shows "sin stock"), V3-3
(SetStock guards `>= reserved`), V3-4 (unique-race → 409 via SQLSTATE 23505),
V3-6 (importer preloads codes — 1 query per file), V3-9 (`[MaxLength]` on all
entity strings + `StringLength` on checkout inputs + migration
`AddPaymentUrlAndFieldLimits`), V3-11 (login `returnTo`, open-redirect-safe),
V3-12 (mobile search row), V3-13 (JSON-LD Product schema), V3-14 (route loading
skeleton), V3-15 (register password confirmation), V3-16 (admin orders status
filter, API + UI), V3-18 (CodeQL workflow), V3-19 (workflow concurrency groups),
V3-20 (compose api healthcheck), V3-21 (dead code removed).

**Also found & fixed during live verification:** `Forbid()`/`ForbidResult`
require a registered authentication scheme — our GUID-token setup has none, so
every "forbidden" path (non-owner order access, **and the long-standing
`AdminAuthFilter` non-admin rejection**) actually threw and returned **500**
instead of 403. Replaced with explicit 403 status results; live-verified all four
paths (owner 200 / admin 200 / other-customer 403 / non-admin write 403).

**Quick-wins round (same day):** V3-10 (sessions capped at 10 per customer,
oldest evicted), #28 (invalid enum values in order-status and promotion requests
now return 400 instead of 409/500), #31 (legal page stubs `/legal/privacidad`,
`/legal/terminos`, `/legal/devoluciones` + footer links — **content pending from
client**, Ley 18.331), #30 (`render.yaml` blueprint documenting all 3 services,
Postgres, env vars, admin static-site headers; region + domains need final values).

**Still open:** V3-5 (migration lock — documented ops constraint), V3-7 (bulk
deletes — skipped deliberately: `ExecuteDeleteAsync` isn't supported by the
InMemory test provider; revisit if volumes grow), V3-8 (search index — later),
V3-17 (emails — needs provider decision), plus v2's #7 (httpOnly cookies),
#18 (admin language), #23 (health detail), #26–#27 (frontend/integration tests)
and the client-blocked deferred list.
