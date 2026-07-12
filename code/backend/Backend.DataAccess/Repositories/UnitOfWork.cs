using Backend.DataAccess.Context;
using Microsoft.EntityFrameworkCore;

namespace Backend.DataAccess.Repositories;

// Runs a multi-step operation atomically: every SaveChanges inside `operation`
// commits together or not at all. Used by checkout so a failure can't leave
// partial state (order without payment, reserved stock without order).
public interface IUnitOfWork
{
    Task ExecuteAsync(Func<Task> operation);
}

public class UnitOfWork(AppDbContext context) : IUnitOfWork
{
    public async Task ExecuteAsync(Func<Task> operation)
    {
        // The InMemory test provider doesn't support transactions — callers that
        // need testable rollback semantics also compensate explicitly (see
        // OrderService.CheckoutAsync), so skipping the transaction is safe there.
        if (!context.Database.IsRelational())
        {
            await operation();
            return;
        }

        await using var transaction = await context.Database.BeginTransactionAsync();
        await operation();
        await transaction.CommitAsync();
    }
}
