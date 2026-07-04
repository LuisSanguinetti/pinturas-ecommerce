# Domain Model

Core entities per [CLAUDE.md](../CLAUDE.md): Product, Variant, Category, Brand,
Inventory, Cart, Order, Customer, Payment, Invoice, Promotion. Plus **Section**
(see below), added to model the two-shop split.

This is the reference model backend entities should be generated from — see
"Working agreement for Claude Code" in the root CLAUDE.md ("model the domain
in `/design` first, then generate entities off it").

## Entity overview

- **Section** — top-level split of the store into "two shops under one company":
  **Automotriz** and **Casa**. A section governs catalog navigation/presentation;
  categories nest within a section and each product belongs to one. Modeled as an
  entity (not an enum) so more sections can be added without a code change. Cart,
  checkout, payments and invoicing are **shared** across sections (one company /
  one RUT / one MVD Factura) — the split is catalog + presentation only.
- **Product** — a sellable item as authored in the admin (section, category,
  brand, description, SEO fields, marketing photos). Price/tax fields are
  seeded/reconciled from the MVD Factura importer via `Product.Code`
  (the invoicing-grade join key — see "Product importer" in CLAUDE.md).
- **Variant** — a purchasable combination of a Product's color and container
  size (liters). Price can override the Product base price; each Variant has
  its own SKU and stock.
- **Category** — hierarchical grouping for storefront navigation (e.g.
  "Interior > Impermeabilizantes").
- **Brand** — manufacturer (e.g. Sherwin Williams, INCA).
- **Inventory** — stock quantity per Variant. Concurrency-guarded (see
  "Non-negotiable obligations" #5 in CLAUDE.md) so simultaneous orders can't
  oversell.
- **Cart** / **CartItem** — pre-order basket, keyed to a Customer or an
  anonymous session.
- **Order** / **OrderItem** — a placed order. `Order` is a state machine (see
  `order-state-machine.md`), reusing the integer-state + helper-mapping
  pattern from prior work (DarkKitchen).
- **Customer** — a registered storefront user (auth via ASP.NET Core Identity
  + a vetted password hasher, per obligation #3).
- **Payment** — a record of a Mercado Pago / dLocal hosted-checkout attempt
  and its result. The app never stores raw card data (PCI, obligation #2).
- **Invoice** — the CFE reference/status for an Order. Emission mechanism is
  isolated behind `IInvoiceService` — see "Invoicing integration" in
  CLAUDE.md; this entity only tracks state (`Pending`, `Emitted`, `Failed`)
  and the provider's document reference once emitted.
- **Promotion** — a discount rule (percentage/fixed, date range, optional
  scope to Category/Product) applied at checkout.

## Entity-relationship diagram

```mermaid
erDiagram
    BRAND ||--o{ PRODUCT : makes
    CATEGORY ||--o{ PRODUCT : groups
    PRODUCT ||--o{ VARIANT : has
    VARIANT ||--|| INVENTORY : "stocked as"

    CUSTOMER ||--o| CART : owns
    CART ||--o{ CART_ITEM : contains
    CART_ITEM }o--|| VARIANT : references

    CUSTOMER ||--o{ ORDER : places
    ORDER ||--o{ ORDER_ITEM : contains
    ORDER_ITEM }o--|| VARIANT : references
    ORDER ||--o| PAYMENT : "paid via"
    ORDER ||--o| INVOICE : "invoiced as"
    PROMOTION }o--o{ ORDER : "applied to"

    PRODUCT {
        guid Id
        string Code "MVD Factura item code, join key"
        string Name
        string Description
        guid CategoryId
        guid BrandId
        decimal BasePrice
        decimal IvaRate
        decimal ImesiRate
    }
    VARIANT {
        guid Id
        guid ProductId
        string Sku
        string Color
        decimal SizeLiters
        decimal PriceOverride "nullable"
    }
    INVENTORY {
        guid Id
        guid VariantId
        int QuantityOnHand
        int QuantityReserved
        int RowVersion "concurrency token"
    }
    CATEGORY {
        guid Id
        guid ParentCategoryId "nullable"
        string Name
        string Slug
    }
    BRAND {
        guid Id
        string Name
    }
    CUSTOMER {
        guid Id
        string Email
        string PasswordHash
        string FullName
    }
    CART {
        guid Id
        guid CustomerId "nullable, anonymous carts allowed"
        guid SessionToken
    }
    CART_ITEM {
        guid Id
        guid CartId
        guid VariantId
        int Quantity
    }
    ORDER {
        guid Id
        guid CustomerId
        int Status "state machine, see order-state-machine.md"
        decimal Total
        datetime PlacedAt
    }
    ORDER_ITEM {
        guid Id
        guid OrderId
        guid VariantId
        int Quantity
        decimal UnitPriceAtPurchase
    }
    PAYMENT {
        guid Id
        guid OrderId
        string Provider "MercadoPago | dLocal"
        string ProviderReference
        int Status
        decimal Amount
    }
    INVOICE {
        guid Id
        guid OrderId
        int Status "Pending | Emitted | Failed"
        string CfeReference "nullable until emitted"
    }
    PROMOTION {
        guid Id
        string Name
        string DiscountType "Percentage | Fixed"
        decimal Value
        datetime StartsAt
        datetime EndsAt
    }
```

## Open questions to resolve before finalizing entities

- Exact IVA/IMESI tax field shape depends on the MVD Factura export format
  (unconfirmed — see "Product importer" in CLAUDE.md).
- `Invoice.CfeReference` shape depends on which of options A/B/C is chosen
  for CFE integration (see "Invoicing integration" in CLAUDE.md) — do not
  build emission logic until that's resolved.
