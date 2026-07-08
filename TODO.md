# TODO — open items (consolidated 2026-07-08)

> Completed work is removed — see git history. Reflects the 2026-07-08 security/
> correctness audit **and the fixes applied right after it**. Backend builds clean,
> 65/65 tests pass, admin builds clean, all fixes verified against the live stack.
>
> Shipped in this pass (now removed): S1 CSRF Origin/Referer guard, S2 login timing
> equalization, N5 sitemap paging, N6 cart-merge stock clamp, A4 atomic purge,
> #20 audit actor-IP + correlation-id, JSON-LD XSS escaping. Earlier: cookie auth,
> targeted promotions + per-line discounts (ADR 0004), refund warning + payment
> marked Refunded, Spanish admin, demo seed, search index, migration lock, etc.

---

## 🔒 Security — remaining open

### S3. Admin can stack promotions to 100% (business guard, optional)
Customer exploits are blocked (server-side prices, per-line cap, anti-Columbia
tests). But an admin creating stackable promos summing ≥100% makes items free
($0 — never negative). If undesired: warn in the admin promo form or add a config
cap (e.g. max total discount %). Not a customer-facing hole.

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
300/min + 10/min auth · React/Angular auto-escape (+ JSON-LD now escaped) · no
secrets committed; prod refuses the placeholder admin password.

---

## 🔧 Correctness — remaining open

### R1. Refund does not restock inventory — needs a client decision
Marking `Refunded` now warns the admin and flips the Payment row, but stock is
NOT returned. Ask the client: do refunded goods come back sellable (→ restock) or
not (damaged/return-to-supplier)? Then implement or close.

---

## 🎯 Promotions — follow-ups (ADR 0004 phase 2+; core DONE)

- **P1. Admin UI for promotion targets.** Engine supports Section/Category/Brand/
  Product targets, but the admin form still only creates store-wide promos; targets
  are seed-only today. Next natural step (also where S3's guard would live).
- **P2. Discount preview in cart/checkout.** Listings show antes/ahora and the
  order stores per-line discounts; the cart/checkout page doesn't preview the
  discount before confirming.
- **P3. Product detail page antes/ahora.** Only listing cards show it today.
- **P4. Coupons (`Code`), conditions (min subtotal/qty), usage limits.** Reserved
  in the ADR; not built. Revisit S3 when coupons land.

---

## 🎨 UX / content — open

- **#31. Legal pages content** (Ley 18.331) — stubs live; text pending client.
- **V3-17. Transactional emails** (order confirmation, password reset) — needs a
  provider decision (Resend/SES) → then an `IEmailService` seam like payments.
  Password reset is the missing half of self-service auth recovery.

---

## 💳 Payments — blocked on credentials (seam ready; method still to define)

Seam in place: `IPaymentGatewayService`, `CheckoutUrl` → storefront redirect,
idempotent webhook (501 stub). When credentials/method arrive:
1. `external_reference` / idempotency key on payment creation.
2. Real gateway (hosted checkout only, never card data) **+ webhook signature
   verification (S4) + tests**.
3. Drive Payment rows from real webhook events (plumbing exists; refund path too).

## ⏸️ Blocked on client / provider

- **CFE / MVD Factura invoicing** — approach undefined (API vs XML vs manual); keep
  behind `IInvoiceService`, don't build until confirmed. Per-line discounts already
  flow so the invoiced amount will be correct.
- **Importer sample export** — parser pluggable/idempotent/dry-run; column mapping
  unverified against a real file.
- **Product images** — R2/S3 bucket, upload UI, `next/image`, full CSP (CSP is the
  last XSS-hardening layer).
- **Analytics** — per-customer (Ley 18.331, needs purpose/consent) and sales;
  deferred by owner.
- **Shipping costs/zones** — business decision.

---

## Suggested order (unblocked)

1. P1 admin promotion-targets UI (+ fold in S3 guard) — makes promotions client-
   manageable; then P2 cart discount preview.
2. R1 — one question to the client, then trivial to implement/close.
3. V3-17 emails once a provider is chosen (unblocks full password reset).
