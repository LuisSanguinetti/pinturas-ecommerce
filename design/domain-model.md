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
- **Promotion** — a discount rule: percentage or fixed amount, a date range, and
  a `Stackable` flag. Applied **per line** at checkout — the single best
  non-stackable promotion per item, plus any stackable ones, capped at the line
  net (never negative; see `adr/0004-promotion-targeting.md`). The applied amount
  is stored on `OrderItem.LineDiscount`; there is no Promotion↔Order join.
- **PromotionTarget** — scopes a Promotion to a **Section**, **Category** (incl.
  its descendants), **Brand**, or **Product**. A promotion can have several;
  **no targets = store-wide**.
- **AuditLog** / **Session** — infrastructure entities (admin write-action trail
  with actor + IP + correlation id, and GUID session tokens). Omitted from the ERD
  below to keep it focused on the transactional core.

## Entity-relationship diagram

```mermaid
erDiagram
    SECTION ||--o{ CATEGORY : organizes
    SECTION ||--o{ PRODUCT : contains
    BRAND ||--o{ PRODUCT : makes
    CATEGORY ||--o{ PRODUCT : groups
    CATEGORY ||--o{ CATEGORY : "parent of"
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

    PROMOTION ||--o{ PROMOTION_TARGET : "scoped by"

    SECTION {
        guid Id
        string Name
        string Slug
    }
    PRODUCT {
        guid Id
        string Code "MVD Factura item code, join key"
        string Name
        string Description
        guid SectionId "nullable"
        guid CategoryId "nullable"
        guid BrandId "nullable"
        decimal BasePrice
        decimal IvaRate
        decimal ImesiRate
        string ImageUrl "nullable, object-storage URL"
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
        uint xmin "Postgres concurrency token"
    }
    CATEGORY {
        guid Id
        guid ParentCategoryId "nullable"
        guid SectionId "nullable"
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
        int Role "Customer | Admin"
    }
    CART {
        guid Id
        guid CustomerId "nullable, anonymous carts allowed"
        guid SessionToken
        datetime CreatedAt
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
        decimal Subtotal "net, tax-exclusive"
        decimal Discount "sum of per-line promotion discounts"
        decimal TaxTotal "IVA + IMESI on discounted net"
        decimal Total "Subtotal - Discount + TaxTotal"
        datetime PlacedAt
        int DeliveryMethod "Pickup | Delivery"
        string ContactPhone
        string ShippingAddress "nullable"
        string ShippingCity "nullable"
    }
    ORDER_ITEM {
        guid Id
        guid OrderId
        guid VariantId
        int Quantity
        decimal UnitPriceAtPurchase "original, pre-discount"
        decimal LineDiscount "promotion discount for this line"
    }
    PAYMENT {
        guid Id
        guid OrderId
        string Provider "MercadoPago | dLocal"
        string ProviderReference "nullable"
        string CheckoutUrl "nullable, hosted-checkout redirect"
        int Status "Pending | Approved | Rejected | Refunded"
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
        bool Stackable
        datetime StartsAt
        datetime EndsAt
    }
    PROMOTION_TARGET {
        guid Id
        guid PromotionId
        int TargetType "All | Section | Category | Brand | Product"
        guid TargetId "nullable, the Section/Category/Brand/Product id"
    }
```

> Promotions are **not** linked to orders. At checkout the best applicable
> promotion(s) are resolved per line (see `adr/0004-promotion-targeting.md`) and
> the resulting amount is written to `ORDER_ITEM.LineDiscount`.

## Open questions to resolve before finalizing entities

- Exact IVA/IMESI tax field shape depends on the MVD Factura export format
  (unconfirmed — see "Product importer" in CLAUDE.md).
- `Invoice.CfeReference` shape depends on which of options A/B/C is chosen
  for CFE integration (see "Invoicing integration" in CLAUDE.md) — do not
  build emission logic until that's resolved.
