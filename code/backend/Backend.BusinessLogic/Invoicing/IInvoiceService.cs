using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Invoicing;

// See design/adr/0003-invoicing-integration-deferred.md. Triggered as a
// discrete step after payment is confirmed (the Order.Paid transition) —
// never coupled to Processing/Shipped/Delivered.
public interface IInvoiceService
{
    Task<Invoice> EmitAsync(Order order);
}
