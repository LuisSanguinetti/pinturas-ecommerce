# ADR 0004 — Promotion targeting & stacking

Status: Accepted · Date: 2026-07-07

## Context

Promotions were store-wide only: a `Promotion` had a type (Percentage/Fixed), a
value and a date range, and checkout applied the single best active one to the
order subtotal (`CalculateBestDiscountAsync`). The client needs discounts scoped
to a **category, product, brand or section** (e.g. "20% en Látex", "15% en
Sherwin-Williams"), and the storefront must show the discount on product listings
(antes/ahora). This also raised the question of whether promotions **stack**.

## Decision

### Model — one targeting mechanism, not per-type lists
Add `PromotionTarget` (a child collection of `Promotion`) instead of separate
product/category/brand columns:

```
Promotion   += Stackable (bool), Targets (0..N)
PromotionTarget { PromotionId, TargetType, TargetId? }
PromotionTargetType = All | Section | Category | Brand | Product
```

- A promotion applies to a product if **any** target matches.
- **Empty targets = store-wide** (backward compatible: admin-created promos stay
  store-wide, existing checkout behaviour unchanged).
- A **Category** target also matches the category's **descendants** (so "Látex"
  hits "Látex Interior"/"Látex Exterior").

### Application — per line, not per order
Targeting requires line-level evaluation. `PromotionEvaluator` (built once per
request from active promotions + category hierarchy) resolves, per line:

- discount amount: Percentage = `net * value/100`; Fixed = `min(value, lineNet)`
  (absolute amount capped at the line net).
- IVA/IMESI are then computed on each line's **discounted** net. For single-line
  carts this is identical to the old order-level math (existing tests unchanged).

### Stacking — best-per-item, opt-in stacking
- By default promotions **do not stack**: per item only the single **best
  non-stackable** promotion applies.
- Promotions flagged `Stackable` **add on top** (of the best non-stackable and of
  each other).
- Total per-line discount is capped at the line net (never a negative price).

### Storefront
Product list responses carry `PromoPrice` (discounted MinPrice) + `PromoName`.
The card shows the original price struck through, the promo price, a `-X%` badge
and the promotion name. Computed by the same evaluator, so listing and checkout
agree.

## Consequences

- `CalculateBestDiscountAsync` is superseded by the evaluator for checkout; kept
  for the simple store-wide case + its tests.
- Fixed-amount promotions are now per matching line (capped), not per order — a
  deliberate semantic change; only meaningful edge case, not covered by tests.
- **Not built yet (follow-ups):** admin UI to edit a promotion's targets (today
  targets are seed-only; admin still creates store-wide promos); coupon `Code`;
  conditions (`MinSubtotal`/`MinQuantity`); usage limits; cart/checkout discount
  preview and order breakdown in the storefront.
- **Invoicing:** line-level discounts are what a future CFE must reflect — the
  discounted line amount is the invoiced amount (see ADR 0003).
