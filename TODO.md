# TODO — open items (consolidated 2026-07-07)

> Everything from audits **v1–v3** and the **`feat/platform-upgrade`** branch that
> was completed has been removed from this file — see git history for what shipped
> (transactional checkout, reservations, rate limiting, ProblemDetails, cookie
> auth, bulk deletes, search index, migration lock, payment seam + webhook stub,
> importer, MaxLengths, CodeQL, Playwright + auth-filter tests, etc.).
> Below is **only what is not done**, verified against the current code.

---

## 🔧 Open — correctness / small

### N5. Sitemap caps at 100 products
`app/sitemap.ts` fetches one page (`pageSize: 100`, the API max). A catalog >100
products silently drops the rest from SEO. Loop pages when the catalog grows.

### N6. Cart merge skips the stock soft-check
`AdoptAnonymousCartAsync` sums quantities without `EnsureStockAvailableAsync`, so
a merged cart can exceed available stock. Checkout still blocks it (authoritative
guard) — the shopper just finds out later. Low.

### A4. Stale-cart purge is no longer atomic
`CartService.PurgeAnonymousAsync` deletes items then carts as two separate
`DeleteWhereAsync` (`ExecuteDeleteAsync`) statements. If the second fails, items
are gone but carts remain — orphan risk, low for a cleanup job. Optional: wrap
both in one transaction.

### #20. Audit log lacks actor IP / correlation id
Audit entries record the actor but no client IP or request correlation id —
weakens traceability. (Pairs with N4 re: trustworthy client IPs.)

---

## 🔒 Open — security follow-ups

### CSRF hardening for the `SameSite=None` session cookie  ← NEW (from platform-upgrade A2)
The session cookie defaults to `SameSite=None; Secure` in production because
storefront + API are cross-site on `*.onrender.com`. `None` removes the CSRF
protection `Lax` gave, and the API accepts the session from the cookie — so
state-changing endpoints (cart, checkout, logout) have a CSRF surface. Add a CSRF
token or a strict Origin/Referer check on unsafe methods **while deployed
cross-site**. Disappears if storefront + API later move to one registrable domain
and `Cookies__SameSite` is flipped to `Lax`.

### N4. X-Forwarded-For is trusted from any source (ops constraint)
`Program.cs` clears `KnownNetworks`/`KnownProxies` (standard for PaaS). Safe
**only** while the API is never directly reachable (true on Render). If hosting
changes, restrict trusted proxies / client IPs — otherwise rate-limit partitions
and audit IPs become spoofable. Document; no code change today.

---

## 🎨 Open — UX / SEO / content

### #18. Language mismatch
Storefront is Spanish, admin is English — pick one and align.

### #31. Legal pages content (Ley 18.331)
Stubs + footer links exist (`/legal/privacidad`, `/legal/terminos`,
`/legal/devoluciones`). **Content pending from client.**

### V3-17. No transactional emails
Order confirmation, password reset (the latter blocks a full self-service reset).
Needs an email-provider decision (Resend / SES) → client question, then an
`IEmailService` seam shaped like the payment seam.

---

## 💳 Open — payments (seam ready; blocked on credentials)

Seam is in place: `IPaymentGatewayService`, `Payment` entity, `CheckoutUrl` →
`OrderResponse.PaymentUrl` → storefront redirect, `POST /api/payments/webhook`
(idempotent, returns 501 while the stub is active). **Remaining before go-live:**
- External reference / idempotency key on payment creation (MP `external_reference`).
- Real Mercado Pago / dLocal credentials + swap the stub (deferred — see below).

---

## ⏸️ Blocked on client / provider (deferred by decision)

- **Invoicing (CFE / MVD Factura) — approach still TO BE DEFINED.** API vs XML
  import vs manual back-office is unresolved; obtain MVD Factura / InvoiCy
  integration docs from Montevideo COMM before designing. Keep behind the single
  `IInvoiceService` seam, triggered as a discrete step **after** payment is
  confirmed. Never build CFE XML / signing / DGI submission ourselves. **Legally
  required to sell in Uruguay — do not implement until confirmed.**
- **Mercado Pago / dLocal credentials** — client's accounts.
- **Importer sample** — real MVD Factura export to confirm column mapping (parser
  is pluggable + idempotent + dry-run; just unverified against a real file).
- **Product images** — R2 / S3 bucket, then `next/image` + full CSP.
- **Per-customer analytics** — owner-deferred; implicates Ley 18.331 (needs
  defined purpose/consent). Keep separate from lower-risk **sales analytics**
  (revenue over time, best-sellers, by section) — also not built, not yet
  requested. Confirm scope before starting either.
- **Shipping costs / zones** — business decision from client.

---

## Suggested order (unblocked work)

1. CSRF hardening (real security gap while cross-site) + N4 documented as ops constraint.
2. N5 (sitemap paging), N6 (cart-merge soft-check), A4 (atomic purge) — small correctness batch.
3. #20 (audit IP/correlation id), #18 (language) — hygiene.
4. Payments: `external_reference` / idempotency key now; credentials + stub swap when they arrive.
5. V3-17 emails — once the client picks a provider.
