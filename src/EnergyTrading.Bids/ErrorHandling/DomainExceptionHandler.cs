using EnergyTrading.Bids.Domain.Errors;
using Microsoft.AspNetCore.Diagnostics;

namespace EnergyTrading.Bids.ErrorHandling;

public class DomainExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception ex, CancellationToken ct)
    {
        if (ex is not DomainException domain)
            return false;

        var status = domain.Code switch
        {
            AuctionErrors.NotOpen or AuctionErrors.DeliveryStarted => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest 
        };

        ctx.Response.StatusCode = status;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = ctx,
            Exception = ex,
            ProblemDetails =
            {
                Status = status,
                Title = domain.Message,
                Extensions = { ["code"] = domain.Code }
            }
        });
    }
}