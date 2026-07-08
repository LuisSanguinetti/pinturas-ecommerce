# Order State Machine

Reuses the integer-state + helper-mapping pattern from prior work (DarkKitchen):
`Order.Status` is stored as an `int` in the database, backed by an `enum` in
`Domain`, with a helper class mapping each state to its valid next states so
transitions are validated in one place rather than scattered across the
codebase.

## States

| Value | State | Meaning |
|-------|-------|---------|
| 0 | `Pending` | Order created, awaiting payment initiation |
| 1 | `PaymentPending` | Redirected to Mercado Pago / dLocal hosted checkout, awaiting result |
| 2 | `Paid` | Payment confirmed by provider webhook/callback |
| 3 | `Processing` | Store is preparing the order (picking/packing) |
| 4 | `Shipped` | Handed to courier |
| 5 | `Delivered` | Customer received the order |
| 6 | `Cancelled` | Cancelled before payment or during processing |
| 7 | `PaymentFailed` | Payment attempt failed or was rejected |
| 8 | `Refunded` | Payment refunded after being Paid/Delivered |

## Transitions

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> PaymentPending : checkout started
    Pending --> Cancelled : customer/abandons or admin cancels

    PaymentPending --> Paid : provider confirms payment
    PaymentPending --> PaymentFailed : provider rejects/times out
    PaymentPending --> Cancelled : customer cancels before confirmation

    PaymentFailed --> PaymentPending : customer retries payment

    Paid --> Processing : store begins fulfillment
    Paid --> Refunded : refund issued before shipment

    Processing --> Shipped : handed to courier
    Processing --> Cancelled : store cancels (e.g. stock issue found late)

    Shipped --> Delivered : delivery confirmed
    Shipped --> Refunded : return/refund after shipment

    Delivered --> Refunded : return/refund after delivery

    Cancelled --> [*]
    PaymentFailed --> [*] : abandoned, no retry
    Refunded --> [*]
    Delivered --> [*]
```

## Stock lifecycle

Stock moves through **reserve → fulfill**, guarded by the Inventory `xmin`
concurrency token (see `domain-model.md`) so simultaneous orders can't oversell
(obligation #5 in CLAUDE.md):

| Event | Inventory effect |
|-------|------------------|
| **Checkout** (order created, then `Pending` → `PaymentPending`) | `QuantityReserved += qty` — atomic; over-reservation is rejected |
| → `Cancelled` (from Pending/PaymentPending/Processing) | release: `QuantityReserved -= qty` |
| → `Shipped` (from Processing) | fulfil: `QuantityOnHand -= qty`, `QuantityReserved -= qty` |
| → `Refunded` **from `Paid`** (not yet shipped) | release the reservation — goods never left |
| → `Refunded` **from `Shipped`/`Delivered`** | **no** auto-restock — the goods physically shipped; a resalable return is a manual admin stock adjustment |

## Pricing & discounts (computed at checkout)

- Unit prices are **net** (tax-exclusive); IVA/IMESI are added on top (IMESI is
  part of the IVA base). All prices come from the server (`Variant.PriceOverride ??
  Product.BasePrice`) — never from the client.
- Active **promotions are applied per line** — best non-stackable + any stackable,
  capped at the line net (see `adr/0004-promotion-targeting.md`). The amount is
  stored on `OrderItem.LineDiscount`; `Order.Discount` is their sum. Tax is then
  computed on each line's **discounted** net.

## Other invariants

- The `Payment` row status tracks the order: `Approved` on `Paid`, `Rejected` on
  `PaymentFailed`, `Refunded` on `Refunded`. Refunds are **bookkeeping only** — the
  actual money return is done manually in the provider (Mercado Pago / dLocal).
- `Invoice` emission (see CLAUDE.md "Invoicing integration") is triggered only on
  the `Paid` transition, as a discrete step after payment confirmation — never
  coupled to `Processing`/`Shipped`/`Delivered`. Still deferred (ADR 0003).
- Only the transitions listed above are valid; `OrderStateMachine` rejects any
  transition not explicitly listed (e.g. `Pending` → `Shipped` directly is invalid).
