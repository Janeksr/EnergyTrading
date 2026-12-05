namespace EnergyTrading.Bids.Endpoints.Auctions;

public static class AuctionEndpoints
{
    public const string Endpoint =  "/auctions";
    
    public static IEndpointRouteBuilder MapAuctionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(Endpoint).WithTags("Auctions");
        group.MapPost("/", CreateAuction.Handle);
        return app;
    }
}