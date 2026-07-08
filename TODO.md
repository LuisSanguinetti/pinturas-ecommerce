# TODO — open items (consolidated 2026-07-08)

> Completed work is removed — see git history. Reflects the 2026-07-08 security/
> correctness audit **and the fixes applied right after it**. Backend builds clean,
> 65/65 tests pass, admin builds clean, all fixes verified against the live stack.
>
> Shipped so far (now removed): S1 CSRF Origin/Referer guard, S2 login timing
> equalization, S3 config discount cap, N5 sitemap paging, N6 cart-merge stock
> clamp, A4 atomic purge, #20 audit actor-IP + correlation-id, R1 refund releases
> pre-shipment stock + warns, P2 cart/checkout discount preview, P3 product-detail
> antes/ahora, JSON-LD XSS escaping, targeted promotions + per-line discounts
> (ADR 0004), cookie auth, Spanish admin, demo seed, search index, migration lock.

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

## 🎯 Promotions — follow-ups (ADR 0004 phase 2+; core + storefront DONE)

- **P1. Admin UI for promotion targets.** Engine supports Section/Category/Brand/
  Product targets, but the admin form still only creates store-wide promos; targets
  are seed-only today. The one substantial promotions piece left — needs backend
  (targets in Promotion request/response + service CRUD) + an Angular target picker.
- **P4. Coupons (`Code`), conditions (min subtotal/qty), usage limits.** Reserved
  in the ADR; not built — larger phase-2 feature.
- (Done: listing antes/ahora, product-detail antes/ahora, cart + checkout discount
  preview, per-line discount stored on orders, config max-discount cap.)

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

1. **P1 admin promotion-targets UI** — the one remaining non-blocked feature; lets
   the client create category/brand/product promos (today seed-only).
2. **P4 coupons** — if the client wants codes/conditions (bigger; after P1).
3. V3-17 emails once a provider is chosen (unblocks full password reset).

Everything else open is blocked on the client/provider (payments method + webhook
signature S4, legal text, email provider, CFE, images bucket, analytics, shipping)
or is a document-only ops note (S5).
