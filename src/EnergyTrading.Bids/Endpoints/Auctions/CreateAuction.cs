using EnergyTrading.Bids.Data;
using EnergyTrading.Bids.Domain.Entities;
using Microsoft.AspNetCore.Http.HttpResults;

namespace EnergyTrading.Bids.Endpoints.Auctions;

public record CreateAuctionRequest(DateTime DeliveryStart);
public record CreateAuctionResponse(Guid Id, DateTime DeliveryStart, string Status);


public static class CreateAuction
{
    public static async Task<Created<CreateAuctionResponse>> Handle(CreateAuctionRequest request, BidsDbContext db, TimeProvider time, CancellationToken ct)
    {
        var auction = Auction.Create(request.DeliveryStart, time.GetUtcNow().UtcDateTime);

        db.Auctions.Add(auction);
        await db.SaveChangesAsync(ct);

        var response = new CreateAuctionResponse(auction.Id, auction.DeliveryStart, auction.Status.ToString());
        return TypedResults.Created($"{AuctionEndpoints.AuctionEndpoint}/{auction.Id}", response);
    }
}