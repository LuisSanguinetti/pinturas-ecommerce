# ADR 0003: CFE invoicing integration approach deferred

## Status
Proposed — blocked on external information, do not implement CFE emission
until this ADR's status changes to Accepted.

## Context
Electronic invoicing (CFE via DGI) is legally required to sell in Uruguay.
The client uses MVD Factura (Montevideo COMM) for invoicing. It's unknown
whether MVD Factura exposes an API for programmatic CFE emission:
- The user manual only documents manual, screen-by-screen emission.
- MVD Factura can import CFE XML; an "MVD Factura POS" integration variant
  exists; `nube.mvdfactura.uy` currently redirects to **InvoiCy**, which does
  have an integration API. An API path may exist but is unconfirmed.

## Decision (pending)
Whichever integration path is confirmed, CFE emission will be isolated
behind a single `IInvoiceService` interface (see `domain-model.md`'s
`Invoice` entity), triggered as a discrete step after payment is confirmed
(the `Paid` transition in `order-state-machine.md`). The rest of checkout
must not depend on which option is chosen:

- **(A) API available** → checkout emits the CFE automatically after payment
  confirmation.
- **(B) XML import / batch** → store generates a compliant payload,
  pushed/imported on a schedule.
- **(C) No integration** → back-office queues orders for manual emission in
  the MVD Factura UI.

## Next step
Obtain MVD Factura / InvoiCy integration docs from Montevideo COMM
(ayuda@mvdfactura.uy / 2402-2516) before designing further. Update this ADR
to Accepted with the confirmed option once known.

## Consequences
- Never build CFE XML generation, digital signing, or DGI submission
  in-house — that remains the provider's responsibility regardless of A/B/C.
- The `Invoice` entity's `Status`/`CfeReference` fields are designed to be
  provider-agnostic so no schema change is needed once the option is
  confirmed.
