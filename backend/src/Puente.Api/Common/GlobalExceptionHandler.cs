using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Puente.Api.Common;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var problem = new ProblemDetails
        {
            Instance = httpContext.Request.Path,
        };
        problem.Extensions["traceId"] = httpContext.TraceIdentifier;

        switch (exception)
        {
            case ValidationAppException validation:
                problem.Status = validation.StatusCode;
                problem.Title = validation.Message;
                problem.Extensions["code"] = validation.Code;
                problem.Extensions["errors"] = validation.Errors;
                break;
            case AppException app:
                problem.Status = app.StatusCode;
                problem.Title = app.Message;
                problem.Extensions["code"] = app.Code;
                break;
            default:
                problem.Status = StatusCodes.Status500InternalServerError;
                problem.Title = "Ocurrió un error inesperado.";
                problem.Extensions["code"] = "server_error";
                break;
        }

        if (problem.Status >= 500)
        {
            logger.LogError(exception, "Error no controlado en {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            logger.LogWarning(exception, "Error controlado {Status} en {Method} {Path}", problem.Status, httpContext.Request.Method, httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = problem.Status!.Value;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
