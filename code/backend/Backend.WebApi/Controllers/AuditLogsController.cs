using Backend.BusinessLogic.Auditing;
using Backend.WebApi.Contracts;
using Backend.WebApi.Filters;
using Microsoft.AspNetCore.Mvc;

namespace Backend.WebApi.Controllers;

// Admin: paginated audit trail of admin write actions, newest first.
[ApiController]
[Route("api/audit-logs")]
[ServiceFilter(typeof(AdminAuthFilter))]
public class AuditLogsController(IAuditService auditService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<AuditLogResponse>>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25)
    {
        var result = await auditService.ListAsync(page, pageSize);
        var items = result.Items
            .Select(a => new AuditLogResponse(
                a.Id, a.Timestamp, a.ActorCustomerId, a.ActorEmail, a.Method, a.Path, a.StatusCode,
                a.ActorIp, a.CorrelationId))
            .ToList();
        return Ok(new PagedResponse<AuditLogResponse>(items, result.Page, result.PageSize, result.Total));
    }
}
