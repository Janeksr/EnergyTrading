using System.Net.Http.Json;
using EnergyTrading.Bids.Domain.Enums;
using EnergyTrading.Bids.Endpoints.Auctions;

namespace EnergyTrading.Bids.IntegrationTests.Infrastructure;

public static class AuctionsApi
{
    public static string CloseUrl(Guid id) => $"{AuctionEndpoints.AuctionEndpoint}/{id}/close";
    
    public static string AddBidUrl(Guid id) => $"{AuctionEndpoints.AuctionEndpoint}/{id}/bids";

    public static string ResultUrl(Guid id) => $"{AuctionEndpoints.AuctionEndpoint}/{id}/result";

    public static async Task<Guid> CreateAuctionAsync(this HttpClient client, DateTime deliveryStart)
    {
        var jsonResponse = await client.PostAsJsonAsync(AuctionEndpoints.AuctionEndpoint, new { deliveryStart });
        jsonResponse.EnsureSuccessStatusCode();

        var response = await jsonResponse.Content.ReadFromJsonAsync<CreateAuctionResponse>();
        return response!.Id;
    }

    public static Task<HttpResponseMessage> PostBidAsync(this HttpClient client, Guid auctionId, BidSide bidSide, string participant, decimal volume = 100, decimal price = 50) 
        => client.PostAsJsonAsync(AddBidUrl(auctionId), new { bidSide, participant, volume, price });
    
    public static async Task<Guid> AddBidAsync(this HttpClient client, Guid auctionId, BidSide bidSide, string participant, decimal volume, decimal price)
    {
        var response = await client.PostBidAsync(auctionId, bidSide, participant, volume, price);
        response.EnsureSuccessStatusCode();

        var bid = await response.Content.ReadFromJsonAsync<BidAuctionResponse>();
        return bid!.Id;
    }

    public static Task<HttpResponseMessage> CloseAuctionAsync(this HttpClient client, Guid auctionId)
        => client.PostAsync(CloseUrl(auctionId), content: null);

    public static Task<HttpResponseMessage> GetResultAsync(this HttpClient client, Guid auctionId)
        => client.GetAsync(ResultUrl(auctionId));
}