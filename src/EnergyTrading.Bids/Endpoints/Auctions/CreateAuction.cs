using EnergyTrading.Bids.Data;
using EnergyTrading.Bids.Domain.Entities;
using Microsoft.AspNetCore.Http.HttpResults;

namespace EnergyTrading.Bids.Endpoints.Auctions;

public class CreateAuction
{
    public record Request(DateTime DeliveryStart);
    public record Response(Guid Id, DateTime DeliveryStart, string Status);
    
    public static async Task<Created<Response>> Handle(Request request, BidsDbContext db, TimeProvider time, CancellationToken ct)
    {
        var auction = Auction.Create(request.DeliveryStart, time.GetUtcNow().UtcDateTime);

        db.Auctions.Add(auction);
        await db.SaveChangesAsync(ct);

        var response = new Response(auction.Id, auction.DeliveryStart, auction.Status.ToString());
        return TypedResults.Created($"{AuctionEndpoints.Endpoint}/{auction.Id}", response);
    }
}