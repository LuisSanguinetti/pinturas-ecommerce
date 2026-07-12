using System.ComponentModel.DataAnnotations;
using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

// See design/adr/0003-invoicing-integration-deferred.md — kept provider-agnostic
// on purpose until the MVD Factura/InvoiCy integration approach is confirmed.
public class Invoice
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Pending;
    [MaxLength(200)]
    public string? CfeReference { get; set; }

    public Order Order { get; set; } = null!;
}
