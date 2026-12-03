using Microsoft.AspNetCore.Diagnostics;
using Szamlazo.Api.Dtos;
using Szamlazo.Application.Services;
using Szamlazo.Application.Households;
using Microsoft.AspNetCore.Mvc;

namespace Szamlazo.Api.Errors;

internal sealed class LedgerExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken token)
    {
        if (exception is HouseholdProblem household)
        {
            var status = household.Kind switch
            {
                HouseholdProblemKind.Missing => StatusCodes.Status404NotFound,
                HouseholdProblemKind.Forbidden => StatusCodes.Status403Forbidden,
                HouseholdProblemKind.Conflict => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status400BadRequest
            };
            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = status, Title = "A háztartási művelet nem hajtható végre.", Detail = household.Message
            }, options: null, contentType: "application/problem+json", cancellationToken: token);
            return true;
        }
        if (exception is not LedgerRequestException problem)
            return false;

        context.Response.StatusCode = problem.IsMissing ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest;
        await context.Response.WriteAsJsonAsync(new ErrorDto(problem.Message), token);
        return true;
    }
}
