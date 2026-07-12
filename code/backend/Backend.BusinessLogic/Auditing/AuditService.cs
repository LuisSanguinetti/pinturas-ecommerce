using Backend.BusinessLogic.Common;
using Backend.DataAccess.Repositories;
using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Auditing;

public class AuditService(IRepository<AuditLog> auditLogs) : IAuditService
{
    private const int MaxPageSize = 100;

    public async Task RecordAsync(
        Guid? actorCustomerId, string? actorEmail, string method, string path, int statusCode,
        string? actorIp = null, string? correlationId = null)
    {
        await auditLogs.AddAsync(new AuditLog
        {
            Id = Guid.NewGuid(),
            Timestamp = DateTime.UtcNow,
            ActorCustomerId = actorCustomerId,
            ActorEmail = actorEmail,
            Method = method,
            Path = path,
            StatusCode = statusCode,
            ActorIp = actorIp,
            CorrelationId = correlationId,
        });
        await auditLogs.SaveChangesAsync();
    }

    public async Task<PagedResult<AuditLog>> ListAsync(int page, int pageSize)
    {
        page = page < 1 ? 1 : page;
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var (items, total) = await auditLogs.GetPagedAsync<DateTime>(
            predicate: null,
            orderBy: a => a.Timestamp,
            page,
            pageSize,
            descending: true);

        return new PagedResult<AuditLog>(items, page, pageSize, total);
    }
}
