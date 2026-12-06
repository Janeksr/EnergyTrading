using EnergyTrading.Bids.Data;
using EnergyTrading.Bids.Domain.Enums;
using Microsoft.AspNetCore.Http.HttpResults;

namespace EnergyTrading.Bids.Endpoints.Auctions;

public class BidAuction
{
    public record Request(BidSide BidSide, string Participant, decimal Volume, decimal Price);
    
    public record Response(Guid Id);
    
    public static async Task<Results<Created<Response>, NotFound>> Handle(Guid auctionId, Request request, BidsDbContext db, TimeProvider time, CancellationToken ct)
    {
        var auction = db.Auctions.SingleOrDefault(x => x.Id == auctionId);
        if (auction is null)
            return TypedResults.NotFound();
    
        var bid = auction.AddBid(request.BidSide, request.Participant, request.Volume, request.Price, time.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(ct);
        
        var response = new Response(bid.Id);
        return TypedResults.Created($"", response);
    }
}