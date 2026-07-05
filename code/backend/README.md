# Backend

.NET 8 Web API. Layered architecture: `Domain`, `DataAccess`, `BusinessLogic`, `WebApi`.

## Projects

- `Backend.Domain` — entities, enums, order state machine.
- `Backend.DataAccess` — `AppDbContext` (Npgsql), generic `Repository<T>`, EF migrations.
- `Backend.BusinessLogic` — services (auth, catalog, cart, orders, promotions, payments, invoicing).
- `Backend.WebApi` — controllers, request/response contracts, filters, DI wiring.
- `Backend.Tests` — xUnit tests.

Run commands from `code/backend` (e.g. `dotnet build Backend.sln`, `dotnet test Backend.sln`).

## Running locally

1. Start a Postgres matching the dev connection string in
   `Backend.WebApi/appsettings.Development.json` (default `localhost:5432`, db `pinturas`).
2. `dotnet run --project Backend.WebApi` (defaults to the `Development` environment).
   On startup the app **applies EF migrations automatically**, seeds the store
   **sections** (Automotriz / Casa), and seeds a **dev admin** from `Seed:Admin`.
   Swagger UI is served in Development.
3. Log in as the dev admin (`POST /api/auth/login`,
   `admin@pinturas.local` / `ChangeMe_123!`) to reach admin-gated endpoints.

`GET /api/health` reports liveness + DB connectivity.

## Configuration & environments

Config layers (later overrides earlier): `appsettings.json` → `appsettings.{Environment}.json`
→ **environment variables** (which win). `ASPNETCORE_ENVIRONMENT` selects the environment.

- **`appsettings.json`** — shared, non-secret only (logging, allowed hosts).
- **`appsettings.Development.json`** — local dev values: Postgres connection string,
  CORS origins (`localhost:3000/4200`), and the **dev admin** (`Seed:Admin`). The
  password here is a throwaway dev placeholder and only applies to a disposable local DB.
- **`appsettings.Production.json`** — non-secret prod tweaks (logging). **All secrets
  and environment-specific values come from environment variables** on the host (Render).

### Required environment variables in Production

| Variable | Purpose |
|---|---|
| `ConnectionStrings__DefaultConnection` | Postgres connection string |
| `Cors__AllowedOrigins__0`, `__1`, … | Storefront/admin origins allowed by CORS |
| `Seed__Admin__Email` / `Seed__Admin__Password` | Initial admin (optional — provision manually if omitted) |

**Admin seeding is environment-aware** (see `Startup/DbInitializer.cs`):
- **Development** seeds the dev admin automatically.
- **Production** only seeds if credentials are supplied via env vars, and **refuses to
  start** if the committed dev placeholder password (`ChangeMe_123!`) is used — so the
  default can never ship to prod. If no admin credentials are configured in Production,
  startup logs a warning and skips seeding (provision the first admin out-of-band).

## Store sections (Automotriz / Casa)

The store is split into two top-level **sections** — Automotriz and Casa —
modeled as a `Section` entity (seeded on startup). Each product belongs to one
section and categories are organized per section, so the storefront can present
two "shops" while **cart, checkout, payments and invoicing stay shared** (one
company / one RUT / one MVD Factura). Filter with `?sectionId=` on
`GET /api/products` and `GET /api/categories`. More sections can be added via
`POST /api/sections` (admin) without any code change.

## Endpoints (high level)

- `auth` — register / login / logout (GUID session tokens; send as `X-Session-Token`).
- `sections` — public GET (drives the two-shop navigation), admin writes.
- `categories`, `brands`, `products` (+ `variants`, stock) — public GET, admin writes.
- `cart` — anonymous (`X-Cart-Token`) or logged-in.
- `orders` — checkout, order history, admin status transitions.
- `promotions` — public active list, admin CRUD.
- `import/products` — admin, seeds/reconciles the catalog from an MVD Factura export.

---

## ⚠️ Assumptions / deferred pieces to revisit

### Product importer — export format UNCONFIRMED

`POST /api/import/products` (admin) reconciles the catalog idempotently, matching
on product **code**, importing only invoicing-grade fields (code, name, unit price,
IVA/IMESI) and never overwriting admin-authored data (category, brand, description,
image, variants, stock). Use `?dryRun=true` (the default) to preview before
committing.

❗ The **real MVD Factura export format is not yet confirmed**. Only a **CSV** parser
(`CsvProductImportParser`) exists, assuming header
`code,name,unitPrice,ivaRate,imesiRate`. When a real sample export is provided by
Montevideo COMM, adjust the column mapping and/or add a new `IProductImportParser`
implementation (XLSX/XML) — the importer resolves parsers by format, so no other
code changes are needed.

### Tax calculation assumption

Order totals compute IVA/IMESI on checkout. The current assumption is that unit
prices are **NET (tax-exclusive)** and IVA/IMESI are added on top (IMESI is part of
the IVA base, per Uruguay). This depends on how MVD Factura prices are expressed and
**may need revisiting once the importer format is confirmed** — if prices come in
tax-inclusive, the calculation in `OrderService.CheckoutAsync` must change.

### Product images — object storage NOT configured

`Product.ImageUrl` holds a public URL. `IImageStorageService` is a seam for uploading
to Cloudflare R2 / S3, but only `NotConfiguredImageStorageService` exists (throws on
upload). Until a bucket + credentials are provisioned, admins set `ImageUrl` to an
already-hosted URL. Wire a real R2/S3 client to enable uploads.

---

## ⚠️ Integrations NOT implemented yet (revisit before go-live)

Two external integrations are **intentionally stubbed** — the surrounding code is
wired behind interfaces so the real implementation can be dropped in later without
reworking checkout/orders. Do NOT assume these work.

### 1. Electronic invoicing — MVD Factura (CFE / DGI) — NOT CONNECTED

- Provider: **MVD Factura (Montevideo COMM)** — contact: ayuda@mvdfactura.uy / 2402-2516.
- Current state: `IInvoiceService` is implemented only by `ManualInvoiceService`,
  which just records an `Invoice` row with `Status = Pending`. **There is no live
  connection to MVD Factura** — nothing is actually emitted to DGI.
- Blocked: it's still unconfirmed whether MVD Factura exposes an API for
  programmatic CFE emission (see `design/adr/0003-invoicing-integration-deferred.md`).
  The integration approach (A: API, B: XML batch, C: manual) cannot be finalized
  until integration docs are obtained from Montevideo COMM.
- ❗ **TODO before go-live:** confirm the integration path, then replace
  `ManualInvoiceService` (not the `IInvoiceService` interface). Electronic invoicing
  is legally required to sell in Uruguay — this cannot ship unresolved.
- Note: never build CFE XML generation, signing, or DGI submission in-house — that
  is always the provider's responsibility.

### 2. Payments — Mercado Pago / dLocal — NOT IMPLEMENTED

- Current state: `IPaymentGatewayService` is implemented only by
  `PendingPaymentGatewayService`, a placeholder that marks the payment "pending"
  and returns a fake reference. **No real Mercado Pago or dLocal call is made**,
  and there is **no provider webhook** — the `POST /api/orders/{id}/confirm-payment`
  endpoint is an admin-triggered stand-in used only so the checkout flow can be
  exercised end to end.
- Blocked: no Mercado Pago / dLocal account or API credentials exist yet.
- ❗ **TODO before go-live:** implement real **hosted checkout** (Mercado Pago
  Checkout Pro / Payment Brick, + dLocal) and a **webhook** with signature
  verification that drives the real `Order.Paid` / `PaymentFailed` transition.
  Replace `PendingPaymentGatewayService` (not the interface).
- ❗ **PCI:** the app must NEVER see or store raw card data — hosted checkout only.
