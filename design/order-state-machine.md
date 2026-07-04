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

## Invariants

- Inventory is decremented (reserved) when an Order moves `Pending` →
  `PaymentPending`, and released back if it moves to `Cancelled` or
  `PaymentFailed` — this is the mechanism satisfying obligation #5 in
  CLAUDE.md (no overselling under concurrent orders). Use the Inventory
  `RowVersion` concurrency token (see `domain-model.md`) to guard the
  decrement.
- `Invoice` emission (see CLAUDE.md "Invoicing integration") is triggered
  only on the `Paid` transition, as a discrete step after payment
  confirmation — never coupled to `Processing`/`Shipped`/`Delivered`.
- Only forward transitions listed above are valid; the helper-mapping class
  in `Domain` should reject any transition not explicitly listed (e.g.
  `Pending` → `Shipped` directly is invalid).
