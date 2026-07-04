# pinturas-ecommerce

Full transactional e-commerce store for a paint retailer in Montevideo,
Uruguay — catalog, cart, checkout, and online payment.

## Repository structure

```
├── design/            UML, domain model, order state machine, ADRs
└── code/
    ├── backend/       .NET 8 Web API (Domain, DataAccess, BusinessLogic, WebApi)
    ├── storefront/    Next.js public store (SSR for SEO)
    └── admin/         Angular 19 SPA, internal store management
```

Each `code/*` project has its own README with setup/run instructions. Run
`npm`/`dotnet` commands from inside the relevant subfolder, not the repo root.

## Stack

.NET 8 + PostgreSQL (backend), Next.js (storefront), Angular 19 (admin),
Mercado Pago / dLocal (payments), hosted on Render (São Paulo region).

See `design/` for the domain model, order state machine, and architecture
decision records.

## Project status — what's left

The **backend** is functionally complete and tested for everything that doesn't
depend on an external account/format. The pieces below are **deferred, blocked on
the client / provider** (not on development). Details + exact TODO locations are in
[`code/backend/README.md`](code/backend/README.md).

| Piece | Status | Blocked on |
|-------|--------|-----------|
| **Payments** (Mercado Pago / dLocal) | Stubbed (`PendingPaymentGatewayService`) | Merchant account + API credentials |
| **CFE e-invoicing** (MVD Factura) — ⚠️ legally required | Stubbed (`ManualInvoiceService`, queues only) | Confirm if MVD Factura has an API + integration docs |
| **Product importer format** | Engine done + tested; only a CSV parser with a *guessed* column layout | A real sample export from MVD Factura |
| **Product image uploads** (R2 / S3) | `ImageUrl` field works; upload is a stub | Object-storage bucket + credentials |

Also not started (separate work): the **storefront (Next.js)** and **admin
(Angular)** are still empty scaffolds. Optional backend follow-up: HTTP-level
integration tests for the auth filters (service-level logic is already tested).

## ⚠️ Hosting — spending limits (do this at subscribe time)

❗ **Set hard spending / cost limits on the hosting account so runaway usage can
never rack up an extreme bill.** This must be configured when subscribing to the
host (Render), since the accounts are in the **client's name and billed to the
client**. Concretely:

- Cap or disable **service auto-scaling** so instances can't multiply under load.
- Set a **billing/spend limit or budget alert** at the account level.
- Watch the usage-based cost drivers: **bandwidth/egress**, **managed Postgres**
  size/backups, and object-storage (R2/S3) egress.
- Prefer fixed-price instance plans over usage-metered ones where possible, and
  keep non-prod environments on the smallest/free tiers.

The goal: an accidental traffic spike, bug, or abuse must **degrade** the site,
not silently generate a huge invoice.
