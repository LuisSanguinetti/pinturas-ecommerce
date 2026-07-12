# AGENTS.md — Project Context

> Root context file. Read this first every session before touching code.
> Detailed design (domain model, order state machine, ADRs) lives in `/design`.
> The application code lives in `/code`. Run commands from the relevant subfolder.

---

## What this project is

A **full transactional e-commerce store** for a paint retailer in **Uruguay**
(Montevideo market). Customers browse a catalog, add to cart, check out, and
**pay online**. Direct competitors for reference: pintelux.com (Fenicio) and
mundocolorpinturas.com.uy (WooCommerce). This build is **custom**, not a
platform install — but the high-risk transactional pieces (payments, invoicing)
are **offloaded to providers**, not hand-built.

Goal: deliver a **solid, safe, maintainable** store the client can run
day-to-day via an admin panel.

---

## Stack (decided)

| Layer            | Choice                                | Notes |
|------------------|---------------------------------------|-------|
| Backend API      | **.NET 8 Web API** (Docker)           | Layered architecture (see conventions) |
| Database         | **PostgreSQL** (EF Core + Npgsql)     | NOT SQL Server — cost/hosting reasons |
| Storefront       | **Next.js** (public store)            | MUST server-render for SEO |
| Admin panel      | **Angular 19 SPA**                    | Internal management UI, no SEO needed |
| Payments         | **Mercado Pago** (+ dLocal)           | Hosted checkout only |
| E-invoicing      | **CFE/DGI via 3rd-party provider API**| Do NOT build XML signing/DGI submission |
| Product images   | **Object storage** (Cloudflare R2 / S3-compatible) | Never store on app-server disk |

**Documented alternative (not active):** if delivery speed is prioritized over
storefront ecosystem depth, the storefront may be swapped to **Angular 19 + SSR**
(`@angular/ssr`) with everything else unchanged. If this switch is made, record
it as an ADR in `/design`. Until then, storefront = Next.js.

---

## Hosting (decided)

**Render** (managed PaaS), all services in the **São Paulo** region (closest
low-latency region to Uruguay — do not host in US/EU).

| Service            | Render type            |
|--------------------|------------------------|
| .NET 8 API         | Docker web service     |
| Next.js storefront | Node web service       |
| Angular admin      | Static site            |
| PostgreSQL         | Managed Postgres (automated backups) |

- All hosting/cloud accounts are in the **client's name and billed to the client**;
  developer is a collaborator, not the account owner.
- HTTPS, restarts, and DB backups are handled by the platform — do not hand-roll.

---

## Non-negotiable obligations (get these right)

1. **Electronic invoicing (CFE) is legally required to sell in Uruguay (DGI).**
   The client uses **MVD Factura (Montevideo COMM)** and holds their facturas
   there. This is a first-class requirement and the single most underestimated
   piece. ⚠️ **The integration approach is NOT yet defined — see "Invoicing
   integration (TO BE DEFINED)" below. Do NOT build the invoicing integration
   until it is confirmed.**
2. **Never handle raw card data (PCI).** Use Mercado Pago / dLocal hosted
   checkout (Checkout Pro / Payment Brick). The app never sees or stores PANs.
3. **Passwords use a vetted hasher** (Argon2 or bcrypt via ASP.NET Core Identity).
   Never invent auth crypto.
4. **Storefront product pages must be crawlable** (SSR). A pure SPA storefront is
   not acceptable — most traffic is organic search (e.g. "pintura
   impermeabilizante Montevideo").
5. **Inventory/stock must stay consistent under concurrent orders.** Guard against
   overselling in the order/checkout flow.

---

## Repository structure

```
company-site/
├── AGENTS.md          ← this file (conventions + pointers)
├── design/            ← UML, domain model, order state machine, ERD, ADRs (Mermaid/PlantUML/Markdown)
└── code/
    ├── backend/       ← .NET 8 Web API
    ├── storefront/    ← Next.js public store
    └── admin/         ← Angular 19 SPA
```

- `package.json` / project roots live inside each `code/*` subfolder — run npm/dotnet
  commands from there, not from repo root.
- Keep all design artifacts **text-based** (Mermaid/PlantUML/Markdown) so they can be
  diffed and edited. No binary diagram files or image-only UML.

---

## Domain model (to be detailed in `/design` before coding entities)

Core entities: **Product, Variant** (color / liter size), **Category, Brand,
Inventory, Cart, Order, Customer, Payment, Invoice, Promotion**.

- **Order is a state machine.** Reuse the integer-state + helper-mapping pattern
  from prior work (DarkKitchen). Model states and transitions in `/design` first.
- Model product **variants** carefully (color + size combinations) — getting the
  product/variant/inventory shape wrong is expensive to unwind later.

---

## Product importer (build this)

The client's products, prices, and (some) images already exist inside
**MVD Factura** as invoicing master data. The store's DB — NOT MVD Factura — is
the source of truth for the **catalog**; MVD Factura remains the source of truth
for **legal invoices only**. So we seed and reconcile via an importer.

Requirements:
- **One-time seed import** of the client's product list: product **code**, name,
  unit **price**, and tax info (IVA / IMESI). Codes are the join key — each store
  product MUST map to its MVD Factura item code so a future CFE references the
  right item.
- **Format-flexible ingestion.** The export format from MVD Factura is not yet
  confirmed (likely CSV/XLSX, possibly XML). Build the importer behind an
  interface with a pluggable parser per format, matching the reflection-based
  importer pattern from prior work (CSV/JSON importers as swappable
  implementations). Add formats as they're confirmed; don't hardcode one.
- **Idempotent + re-runnable.** Match on product code: insert new, update changed
  (esp. price), never duplicate. Support a dry-run/report mode before committing.
- **Importer only carries invoicing-grade fields.** Rich e-commerce data
  (categories, variants, descriptions, marketing photos, stock, SEO) is authored
  in the admin panel and lives only in the store DB — the importer does not
  overwrite those.
- **Images:** treat MVD Factura "pictures" as UNCONFIRMED (likely the invoice
  logo, not product photography). Do not assume the importer sources product
  photos from there until confirmed. Product images upload to object storage via
  the admin.

---

## Invoicing integration (TO BE DEFINED — do not implement yet)

⚠️ **This section is intentionally unresolved. Do NOT write CFE emission code
until the open question below is answered. When it's resolved, replace this
section with the chosen approach and an ADR in `/design`.**

Provider: **MVD Factura (Montevideo COMM)**. Contact: ayuda@mvdfactura.uy /
2402-2516.

**Open question that blocks implementation:**
Does MVD Factura expose an **API for programmatic CFE emission**?
- The user manual only documents manual, screen-by-screen emission.
- It can import CFE XML; there is an "MVD Factura POS" integration variant; and
  `nube.mvdfactura.uy` currently redirects to **InvoiCy** (a platform that does
  have an integration API). So an API path may exist but is UNCONFIRMED.
- **ACTION:** obtain MVD Factura / InvoiCy integration docs from Montevideo COMM
  before designing this.

Depending on the answer, the flow will be one of:
- **(A) API available** → checkout emits the CFE automatically after payment
  confirmation.
- **(B) XML import / batch** → store generates a compliant payload, pushed/
  imported on a schedule.
- **(C) No integration** → back-office queues orders for manual emission in the
  MVD Factura UI.

**Design constraint (applies regardless):** isolate CFE emission behind a single
`IInvoiceService` (or equivalent) interface, triggered as a discrete step AFTER
payment is confirmed. The rest of checkout must not depend on which of A/B/C is
chosen, so the invoicing method can be swapped in later without reworking orders
or payments. Never build CFE XML generation, digital signing, or DGI submission
ourselves — that is the provider's responsibility.

---

## Backend conventions (.NET 8)

Carry the proven patterns forward:

- **Layered architecture:** `Domain`, `DataAccess`, `BusinessLogic`, `WebApi`.
- **Generic Repository pattern** over EF Core (`Repository<T>`). This abstraction is
  what makes the Postgres choice cheap — keep queries in LINQ, avoid raw SQL.
- **GlobalExceptionFilter** returning **RFC 9457 ProblemDetails**.
- **GUID token-based auth** via a session service + auth filter. Postgres `uuid` is
  native and ideal for this.
- Use **`dotnet format`** for formatting. **Never** use `dotnet clean` for
  formatting/lint purposes.

### Postgres migration notes (moving off SQL Server)
- Swap package `Microsoft.EntityFrameworkCore.SqlServer` → `Npgsql.EntityFrameworkCore.PostgreSQL`.
- Config: `UseSqlServer(...)` → `UseNpgsql(...)`; update connection string format.
- Generate migrations **fresh** against Postgres (`dotnet ef migrations add InitialCreate`),
  don't port SQL Server migrations.
- Watch: raw SQL / `FromSqlRaw` (dialect-specific), string case sensitivity, and any
  manually-specified column types.

---

## Frontend conventions

### Storefront (Next.js)
- Server-render product and category pages for SEO. Meta tags, semantic HTML, sitemap.
- Talks to the .NET API over HTTP; images served from object storage.

### Admin (Angular 19)
- Standalone components, **Core / Shared / Features** architecture:
  - **Core** = app-wide logic/services/guards/interceptors (no UI).
  - **Shared** = reusable UI components with `@Input`/`@Output` only (no service calls).
  - **Features** = route-specific components.
- SPA is fine here (no SEO requirement).

---

## Future work (deferred — do not build until asked)

- **Per-customer analytics / profiling.** The owner wants to analyze customers'
  purchases and behavior ("their buys and other stuff"). **Deferred by the user —
  do not build until they spec it.** The transactional data already supports it
  (each Order is tied to a `CustomerId` with items/amounts/timestamps/status), but
  there is no `CustomersController`, per-customer history endpoint, aggregates
  (total spent, AOV, favorites), admin customer screen, or behavioral tracking.
  ⚠️ Per-customer profiling implicates Uruguay's data-protection law (Ley 18.331,
  URCDP) — needs a defined purpose/consent. Keep it separate from aggregate
  **sales analytics** (revenue over time, best-sellers, sales by section
  Automotriz vs Casa), which is lower-risk and also not built yet. Confirm scope
  with the user before starting either.

---

## Working agreement for Codex

- Prefer **targeted, line-level changes** over full rewrites.
- **Model the domain in `/design` first**, then generate entities off it.
- When a significant technical decision is made, write a short **ADR** in `/design`.
- Don't introduce new infrastructure or a second data store without flagging it.
- Ask before adding paid third-party services beyond those listed above.
