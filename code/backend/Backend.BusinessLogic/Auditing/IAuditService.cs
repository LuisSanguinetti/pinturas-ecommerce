using Backend.BusinessLogic.Common;
using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Auditing;

public interface IAuditService
{
    Task RecordAsync(Guid? actorCustomerId, string? actorEmail, string method, string path, int statusCode);
    Task<PagedResult<AuditLog>> ListAsync(int page, int pageSize);
}
