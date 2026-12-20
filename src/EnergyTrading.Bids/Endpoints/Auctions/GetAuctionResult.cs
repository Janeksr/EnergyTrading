using EnergyTrading.Bids.Data;
using EnergyTrading.Bids.Domain.Enums;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace EnergyTrading.Bids.Endpoints.Auctions;

public record AuctionResultResponse(Guid AuctionId, string Status);

public static class AuctionResultStatus
{
    public const string Open = "Open";
    public const string ClearingInProgress = "ClearingInProgress";
    public const string Cleared = "Cleared";
}

public static class GetAuctionResult
{
    public static async Task<Results<Ok<AuctionResultResponse>, NotFound>> Handle(Guid auctionId, BidsDbContext db, CancellationToken ct)
    {
        var auction = await db.Auctions
            .AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == auctionId, ct);

        if (auction is null)
            return TypedResults.NotFound();

        var status = auction.Status switch
        {
            AuctionStatus.Open => AuctionResultStatus.Open,
            AuctionStatus.Closed => AuctionResultStatus.ClearingInProgress,
            AuctionStatus.Cleared => AuctionResultStatus.Cleared,
            _ => throw new NotSupportedException($"Auction status {auction.Status} is not supported.")
        };

        return TypedResults.Ok(new AuctionResultResponse(auction.Id, status));
    }
}
