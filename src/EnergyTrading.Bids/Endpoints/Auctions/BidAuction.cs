using EnergyTrading.Bids.Data;
using EnergyTrading.Bids.Domain.Enums;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace EnergyTrading.Bids.Endpoints.Auctions;

public record BidAuctionRequest(BidSide BidSide, string Participant, decimal Volume, decimal Price);
public record BidAuctionResponse(Guid Id);

public static class BidAuction
{
    public static async Task<Results<Created<BidAuctionResponse>, NotFound>> Handle(Guid auctionId, BidAuctionRequest request, BidsDbContext db, TimeProvider time, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        // HOLDLOCK keeps a shared lock on the auction row until commit:
        // concurrent bids don't block each other, but closing the auction
        // waits for in-flight bids, so no bid can land in a closed auction.
        var auction = await db.Auctions
            .FromSql($"SELECT * FROM Auctions WITH (HOLDLOCK) WHERE Id = {auctionId}")
            .SingleOrDefaultAsync(ct);
        
        if (auction is null)
            return TypedResults.NotFound();

        var bid = auction.AddBid(request.BidSide, request.Participant, request.Volume, request.Price, time.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return TypedResults.Created($"{AuctionEndpoints.AuctionEndpoint}/{auctionId}/bids/{bid.Id}", new BidAuctionResponse(bid.Id));
    }
}