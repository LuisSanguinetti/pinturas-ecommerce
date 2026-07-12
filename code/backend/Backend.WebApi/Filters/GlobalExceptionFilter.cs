using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Backend.WebApi.Filters;

// Returns RFC 9457 ProblemDetails for any unhandled exception.
// Only intentional, domain-thrown exception types have their message exposed —
// anything else (DB/infra errors) returns a generic message so internals are
// never disclosed to clients. Full details always go to the server log.
public class GlobalExceptionFilter(ILogger<GlobalExceptionFilter> logger) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        logger.LogError(context.Exception, "Unhandled exception on {Path}", context.HttpContext.Request.Path);

        var (statusCode, title, detail) = context.Exception switch
        {
            InvalidOperationException e => (StatusCodes.Status409Conflict, "Conflict", e.Message),
            ArgumentException e => (StatusCodes.Status400BadRequest, "Bad request", e.Message),
            KeyNotFoundException e => (StatusCodes.Status404NotFound, "Not found", e.Message),
            UnauthorizedAccessException e => (StatusCodes.Status401Unauthorized, "Unauthorized", e.Message),
            _ => (StatusCodes.Status500InternalServerError, "Internal server error",
                "An unexpected error occurred. Please try again later."),
        };

        context.Result = new ObjectResult(new ProblemDetails
        {
            Type = $"https://httpstatuses.com/{statusCode}",
            Title = title,
            Detail = detail,
            Status = statusCode,
            Instance = context.HttpContext.Request.Path,
        })
        {
            StatusCode = statusCode,
        };

        context.ExceptionHandled = true;
    }
}
