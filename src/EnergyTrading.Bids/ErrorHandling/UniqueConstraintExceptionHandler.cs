using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EnergyTrading.Bids.ErrorHandling;

public class UniqueConstraintExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception ex, CancellationToken ct)
    {
        if (ex is not DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } }) 
            return false;

        ctx.Response.StatusCode = StatusCodes.Status409Conflict;
        
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = ctx,
            Exception = ex,
            ProblemDetails =
            {
                Title = PersistenceErrors.DuplicateTitle,
                Extensions = { ["code"] = PersistenceErrors.Duplicate },
                Status = StatusCodes.Status409Conflict
            }
        });
    }
}