using System.Diagnostics;
using ClaimLens.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ClaimLens.Claims.Api.Infrastructure;

/// <summary>
/// Maps expected failures to RFC 9457 problem responses. Anything it does not recognise returns false, so the
/// default handler produces a 500 (without exception details outside Development) and logs it as an error.
/// </summary>
public class ApiExceptionHandler(IProblemDetailsService problemDetails, ILogger<ApiExceptionHandler> logger)
    : IExceptionHandler
{
    private const int SqlPrimaryKeyViolation = 2627;
    private const int SqlUniqueIndexViolation = 2601;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        ProblemDetails problem;

        switch (exception)
        {
            case DomainRuleException:
                logger.LogInformation("Business rule violated: {Message}", exception.Message);
                problem = new ProblemDetails
                {
                    Status = StatusCodes.Status422UnprocessableEntity,
                    Title = "Business rule violated",
                    Detail = exception.Message,
                };
                break;

            case ArgumentException:
                logger.LogWarning("Invalid request: {Message}", exception.Message);
                problem = new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Invalid request",
                    Detail = exception.Message,
                };
                break;

            case DbUpdateException { InnerException: SqlException { Number: SqlPrimaryKeyViolation or SqlUniqueIndexViolation } }:
                logger.LogWarning(exception, "Unique constraint conflict");
                problem = new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Conflict",
                    Detail = "The record conflicts with an existing one; retry the request.",
                };
                break;

            default:
                return false;
        }

        problem.Extensions["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier;
        httpContext.Response.StatusCode = problem.Status!.Value;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }
}
