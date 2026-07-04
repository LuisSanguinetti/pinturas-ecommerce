namespace Backend.Domain.Enums;

// Provider-agnostic on purpose — see design/adr/0003-invoicing-integration-deferred.md.
// Do not add provider-specific fields/states until the CFE integration approach is confirmed.
public enum InvoiceStatus
{
    Pending = 0,
    Emitted = 1,
    Failed = 2,
}
