using EnergyTrading.Bids.Data;
using EnergyTrading.Bids.Domain.Enums;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace EnergyTrading.Bids.Endpoints.Auctions;

// Price, volume and accepted bids are null until the auction is cleared.
// For a cleared auction only the price can be null: it means that nothing was traded.
public record AuctionResultResponse(
    Guid AuctionId,
    string Status,
    decimal? ClearingPrice = null,
    decimal? Volume = null,
    IReadOnlyList<AcceptedBidResponse>? AcceptedBids = null);

public record AcceptedBidResponse(string Side, string Participant, decimal Volume);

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

        return auction.Status switch
        {
            AuctionStatus.Open => TypedResults.Ok(new AuctionResultResponse(auctionId, AuctionResultStatus.Open)),
            AuctionStatus.Closed => TypedResults.Ok(new AuctionResultResponse(auctionId, AuctionResultStatus.ClearingInProgress)),
            AuctionStatus.Cleared => TypedResults.Ok(await LoadClearedAsync(auctionId, db, ct)),
            _ => throw new NotSupportedException($"Auction status {auction.Status} is not supported.")
        };
    }

    // The result is saved together with the Cleared status and never changes, so a separate query is safe.
    private static async Task<AuctionResultResponse> LoadClearedAsync(Guid auctionId, BidsDbContext db, CancellationToken ct)
    {
        var result = await db.Results
            .AsNoTracking()
            .SingleAsync(r => r.AuctionId == auctionId, ct);

        // Only the published columns are read: limit prices stay in the database.
        var accepted = await (
            from a in db.AcceptedBids
            join b in db.Bids on a.BidId equals b.Id
            where a.AuctionId == auctionId
            orderby b.Side, b.Participant
            select new { b.Side, b.Participant, a.AcceptedVolume }).ToListAsync(ct);

        return new AuctionResultResponse(
            auctionId,
            AuctionResultStatus.Cleared,
            result.ClearingPrice,
            result.Volume,
            accepted.Select(x => new AcceptedBidResponse(x.Side.ToString(), x.Participant, x.AcceptedVolume)).ToList());
    }
}
