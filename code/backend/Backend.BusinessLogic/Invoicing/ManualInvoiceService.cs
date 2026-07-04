using Backend.DataAccess.Repositories;
using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.BusinessLogic.Invoicing;

// Default/safe option (C) from design/adr/0003-invoicing-integration-deferred.md:
// queues the order for manual CFE emission in the MVD Factura UI, since the
// API-availability question (option A) is still unconfirmed. Do not build CFE
// XML generation, signing, or DGI submission here or anywhere else — swap this
// implementation out (not the interface) once the integration path is known.
public class ManualInvoiceService(IRepository<Invoice> invoices) : IInvoiceService
{
    public async Task<Invoice> EmitAsync(Order order)
    {
        var invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            Status = InvoiceStatus.Pending,
        };

        await invoices.AddAsync(invoice);
        await invoices.SaveChangesAsync();
        return invoice;
    }
}
