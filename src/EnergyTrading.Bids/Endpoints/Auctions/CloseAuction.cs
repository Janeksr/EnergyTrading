using EnergyTrading.Bids.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace EnergyTrading.Bids.Endpoints.Auctions;

public record CloseAuctionResponse(Guid Id, string Status);

public static class CloseAuction
{
    public static async Task<Results<Ok<CloseAuctionResponse>, NotFound>> Handle(Guid auctionId, BidsDbContext db, CancellationToken ct)
    {
        var auction = await db.Auctions.SingleOrDefaultAsync(x => x.Id == auctionId, ct);
        if (auction is null)
            return TypedResults.NotFound();

        auction.Close();
        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(new CloseAuctionResponse(auction.Id, auction.Status.ToString()));
    }
}