# TODO — open items (consolidated 2026-07-08)

> Completed work is removed — see git history. Backend builds clean, **69/69 tests
> pass**, admin builds clean, all fixes verified against the live stack.
>
> Shipped so far (now removed): S1 CSRF guard, S2 login timing, S3 config discount
> cap, N5 sitemap paging, N6 cart-merge stock clamp, A4 atomic purge, #20 audit
> IP + correlation-id, R1 refund releases pre-shipment stock, P1 **admin promotion-
> targets UI** (create/edit/delete targeted promos, verified E2E) + promotion
> service hardening (UTC dates, atomic target swap), P2/P3 discount visibility,
> JSON-LD XSS escaping, targeted promotions + per-line discounts (ADR 0004), cookie
> auth, Spanish admin, demo seed, search index, migration lock. CodeQL workflow
> removed (needs paid GHAS on private repos).

---

## 📋 Client decisions (meeting 2026-08-19) — now defined

1. **Invoicing = MANUAL (Option C).** On a paid order, **notify the company** (email +
   an admin "pending invoicing" queue) with the order's MVD Factura **item codes + tax**;
   staff emit the CFE **by hand** in MVD Factura. No API/XML. → Build `IInvoiceService`
   as notify + back-office view; unblocks the invoicing decision.
2. **Prices are TAX-INCLUSIVE.** ⚠️ Prices already include IVA/IMESI. **Change the
   pricing engine**: today it treats prices as NET and adds tax on top — must switch to
   gross prices and **back out** net + tax (for the CFE breakdown). Affects OrderService,
   cart/checkout totals, importer, and the discounted line.
3. **Shipping** = **free over a minimum purchase, else a paid flat fee** (get the
   threshold $ and the fee $). Applies to Delivery; Pickup is free. Both methods offered.
4. **Payments** = **bank transfer (offline)** + **Mercado Pago OR dLocal**. Transfer =
   order goes "awaiting transfer", staff confirm → Paid. Pick MP vs dLocal (fees noted).
5. **Filter by brand** on the storefront (API already supports `brandId`; needs UI).
6. **Casa price restrictions**: some **Casa** prices have limits to publish on the web
   (⚠️ clarify the exact rule — minimum price? don't publish some? supplier agreement?).
   **Automotriz is free** (no restriction).
7. **Product data is dirty**: their export has **duplicates, wrong codes, wrong prices** →
   need a **cleaned file**; importer must dedup on code + report anomalies before commit.
8. **Demo**: client wants to review the **Automotriz** section next.

---

## 🔒 Security — remaining open

### S4. Webhook signature verification — at payment-integration time
`POST /api/payments/webhook` returns 501 while stubbed (safe). When the real
Mercado Pago/dLocal gateway lands, its `ParseWebhookAsync` MUST verify the provider
signature (the endpoint delegates that on purpose). Add signature + replay tests then.

### S5. X-Forwarded-For trusted from any source (ops constraint)
Safe only while the API isn't directly reachable (true on Render). If hosting
changes, restrict trusted proxies. Document-only. (Now that audit logs client IP,
this also affects audit-trail trustworthiness — same constraint.)

### Audit conclusion — verified SOLID, do not re-litigate
PBKDF2 (ASP.NET Identity) · random-GUID sessions, 12 h expiry, 10/customer cap,
revoked on password change, httpOnly cookie, **login timing equalized** · **CSRF
Origin guard on cookie-auth unsafe methods** · authz: checkout verifies cart
ownership, orders owner-or-admin, admin endpoints role-gated, importer admin-only
+ 20k-row cap · prices/discounts 100% server-side, per-line discount capped (no
negative totals; 2 anti-Columbia tests) · overselling guarded (xmin + reserve/
compensate) · EF LINQ only · ProblemDetails hides infra errors · rate limits
300/min + 10/min auth · React/Angular auto-escape (+ JSON-LD now escaped) ·
**config discount cap (`Promotions:MaxDiscountPercent`, default 100)** · no
secrets committed; prod refuses the placeholder admin password.

Note: **R1 resolved** — refund from Paid releases the reservation (verified:
checkout reserved 3 → refund → 0); refund AFTER shipment stays a manual stock
call by design (admin is warned). Nothing open on correctness.

---

## 🎯 Promotions — follow-ups (ADR 0004; core + admin UI + storefront DONE)

- **P4. Coupons (`Code`), conditions (min subtotal/qty), usage limits.** Reserved
  in the ADR; not built — larger phase-2 feature. Only remaining promotions work.
- (Done: targeting engine, **admin target picker (P1)**, listing/detail/cart/
  checkout antes-ahora, per-line discount on orders, config max-discount cap.)

---

## 🎨 UX / content — open

- **#31. Legal pages content** (Ley 18.331) — stubs live; text pending client.
- **V3-17. Transactional emails + password recovery** — **client requirement
  (confirmed)**. Needs an email-sending provider (Resend/SES) + a sending address on
  the store domain, then an `IEmailService` seam like payments. Covers: order
  confirmation email **and the "forgot my password" self-service reset flow**
  (which does not exist yet — this is the password-recovery system the client asked for).

---

## 🚀 Release / go-live — NOT STARTED (nothing is deployed)

The app runs locally (Docker) but has never been deployed. Even setting payments +
invoicing aside, going live needs:

- **Deploy to Render** — create the 3 services + managed Postgres from `render.yaml`
  (currently a blueprint only).
- **Region** → change `oregon` placeholder to **`sao-paulo`** (all services + DB).
- **Real admin credentials** — set `Seed__Admin__Email/Password` in the Render
  dashboard (prod refuses the committed placeholder).
- **Custom domain(s)** — needed for SEO and to flip the session cookie from
  `SameSite=None` to **`Lax`** once storefront + API share a registrable domain
  (set `Cookies__SameSite`). Update `Cors__AllowedOrigins` + `NEXT_PUBLIC_*` to real domains.
- **Admin API URL** — `environment.Production.ts` still has a placeholder; set the
  real prod API URL before building the Angular admin.
- **Real catalog data** — load the client's actual products/prices (see importer
  below) instead of demo seed.
- **Account spending limits** — configure at subscribe time (client's account).

## 💳 Payments — method defined; blocked on credentials

**Defined:** **bank transfer (offline)** + **Mercado Pago OR dLocal** (pick one). Seam in
place: `IPaymentGatewayService`, `CheckoutUrl` → storefront redirect, idempotent webhook
(501 stub). To finish:
1. **Transfer path** — offline method (order → awaiting transfer → staff confirm → Paid);
   no gateway needed, buildable now.
2. `external_reference` / idempotency key on payment creation (MP/dLocal).
3. Real gateway (hosted checkout only, never card data) **+ webhook signature
   verification (S4) + tests** — needs the client's MP/dLocal credentials.
4. Drive Payment rows from real webhook events (plumbing exists; refund path too).

### ⚠️ BEFORE RELEASE — payment hardening + testing (do NOT go live without this)
The payment path handles money, so once the real gateway is wired it must be
security-reviewed and tested before launch:
- **Webhook signature verification** (S4) — reject any unsigned/forged callback.
- **Idempotency / replay** — the same webhook delivered twice must not double-pay,
  double-ship, or double-invoice (test replays explicitly).
- **Amount/currency integrity** — confirm the amount the provider reports matches
  the order total server-side; never trust the redirect/client for paid state.
- **Order-state races** — a webhook arriving during checkout/cancel/refund must not
  corrupt state (only `PaymentPending → Paid/PaymentFailed` is valid).
- **Failure & timeout handling** — provider down / no callback → the stale-order
  expiry job already cancels + releases stock; verify it end-to-end.
- **Integration tests** covering all of the above, plus a sandbox test with real
  Mercado Pago/dLocal test credentials before real money flows.

## 🧱 To build — defined by the client (2026-08-19), not started

- **Tax-inclusive pricing (big change).** Prices include IVA/IMESI. Switch OrderService
  from "net + tax on top" to **gross prices** and back out net + tax; the discounted line
  and the CFE breakdown derive from gross. Update the importer (prices are gross). Add
  tests for the new math.
- **Manual invoicing (`IInvoiceService`).** On Paid: send the company an email + add an
  admin **"pending invoicing" queue** showing order items with their MVD Factura codes +
  net/IVA breakdown, so staff emit the CFE by hand. No API/XML.
- **Bank-transfer payment path.** New offline method: order → "awaiting transfer", staff
  confirm receipt → Paid. Alongside MP/dLocal (hosted checkout).
- **Shipping.** Free over a minimum purchase, else a flat fee (get $ threshold + $ fee).
  Delivery only; Pickup free. Add shipping cost to the order total.
- **Casa price restriction.** Some Casa prices can't be published freely — enforce the
  rule once clarified (min price? exclude products?). Automotriz unrestricted.
- **Importer data hygiene.** Client export has duplicates / wrong codes / wrong prices —
  dedup on code, report anomalies in dry-run, never commit bad rows silently.

## ⏸️ Blocked on client / provider

- **Importer sample export** — parser pluggable/idempotent/dry-run; column mapping
  unverified against a real file. Needs the **cleaned** file (see data hygiene above).
- **Product images** — R2/S3 bucket, upload UI, `next/image`, full CSP (CSP is the
  last XSS-hardening layer).
- **Sales analytics** — **requested by the client (confirmed)**: revenue over time,
  best-sellers, sales by section (Automotriz/Casa). Build with Uruguay data-protection
  law in mind (**Ley 18.331 / URCDP**): aggregate sales metrics are low-risk;
  **per-customer profiling** needs a defined purpose + consent — keep the two separate.
- **Online ↔ physical-store stock** — the client has a **physical shop that sells the
  same inventory**. Today the store DB is the only source of stock, so an in-shop sale
  won't reduce online stock → risk of overselling online. Decide the approach with the
  client: (a) staff adjust stock in the admin, (b) periodic import, or (c) POS/stock
  sync — depends on how their point-of-sale works.
- **Shipping** — model defined (free over $X, else flat fee); build item above. Only
  the exact **$ threshold + fee** are pending from the client.

---

## Release blockers (excluding payments + MVD Factura, which the user knows)

To actually go live, these still stand — most are in sections above:
1. **Product images / object storage** (R2/S3 bucket + upload UI) — no way to add real photos today.
2. **Real catalog data** (run importer on the client's real export).
3. **Legal pages content** (#31 — privacy policy required by Ley 18.331; client text).
4. **Password-reset + order emails** (V3-17 — needs email provider).
5. **Deployment / go-live** (section above — Render, domain, env, region).
6. **Shipping costs** — only if delivering (pickup-only can launch without).

## Suggested order (unblocked, buildable now)

1. **Object storage + image upload** (R2 or S3 — one decision) — biggest usability gap.
2. **V3-17 emails** (Resend/SES — one decision) — order confirmation + password reset.
3. **P4 coupons** — if the client wants codes/conditions.

Blocked on client/provider: payments method + webhook signature (S4), MVD Factura
CFE approach, real importer export, legal text, analytics, shipping. Ops note: S5.
