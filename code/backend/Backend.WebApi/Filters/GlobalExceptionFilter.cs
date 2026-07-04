using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Backend.WebApi.Filters;

// Returns RFC 9457 ProblemDetails for any unhandled exception, per CLAUDE.md backend conventions.
public class GlobalExceptionFilter(ILogger<GlobalExceptionFilter> logger) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        logger.LogError(context.Exception, "Unhandled exception");

        var statusCode = context.Exception switch
        {
            InvalidOperationException => StatusCodes.Status409Conflict,
            ArgumentException => StatusCodes.Status400BadRequest,
            KeyNotFoundException => StatusCodes.Status404NotFound,
            UnauthorizedAccessException => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status500InternalServerError,
        };

        context.Result = new ObjectResult(new ProblemDetails
        {
            Type = $"https://httpstatuses.com/{statusCode}",
            Title = context.Exception.GetType().Name,
            Detail = context.Exception.Message,
            Status = statusCode,
            Instance = context.HttpContext.Request.Path,
        })
        {
            StatusCode = statusCode,
        };

        context.ExceptionHandled = true;
    }
}
