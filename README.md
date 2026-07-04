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
