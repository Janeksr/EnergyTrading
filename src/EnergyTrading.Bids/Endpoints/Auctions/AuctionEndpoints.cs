namespace EnergyTrading.Bids.Endpoints.Auctions;

public static class AuctionEndpoints
{
    public const string AuctionEndpoint =  "/auctions";
    
    public static IEndpointRouteBuilder MapAuctionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(AuctionEndpoint).WithTags("Auctions");
        group.MapPost("/", CreateAuction.Handle);
        group.MapPost("/{auctionId:guid}/bids", BidAuction.Handle);
        group.MapPost("/{auctionId:guid}/close", CloseAuction.Handle);
        group.MapGet("/{auctionId:guid}/result", GetAuctionResult.Handle);
        return app;
    }
}