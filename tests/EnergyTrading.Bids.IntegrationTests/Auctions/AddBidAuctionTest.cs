using System.Net;
using System.Net.Http.Json;
using EnergyTrading.Bids.Domain.Enums;
using EnergyTrading.Bids.Endpoints.Auctions;
using EnergyTrading.Bids.IntegrationTests.Infrastructure;

namespace EnergyTrading.Bids.IntegrationTests.Auctions;

public class AddBidAuctionTest(BidsApiFactory factory) : IClassFixture<BidsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();
    private readonly DateTime _now = factory.Time.GetUtcNow().UtcDateTime;
    
    [Fact]
    public async Task Post_ValidBidToAuction_Returns201()
    {
        // Arrange
        var auctionId = await CreateValidAuction(1);
        var bidSide = BidSide.Sell;
        var participant = "Seller1";
        decimal volume = 100;
        decimal price = 50;
        
        // Act
        var response = await _client.PostAsJsonAsync(AddBidUrl(auctionId), new {  bidSide, participant, volume, price });
        
        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
    
    private async Task<Guid> CreateValidAuction(int hour)
    {
        var deliveryStart = _now.AddDays(1).AddHours(hour);
        var jsonResponse = await _client.PostAsJsonAsync(AuctionEndpoints.AuctionEndpoint, new { deliveryStart });
        jsonResponse.EnsureSuccessStatusCode();
        
        var response = await jsonResponse.Content.ReadFromJsonAsync<CreateAuctionResponse>();
        return response!.Id;
    }

    private static string AddBidUrl(Guid id) => $"{AuctionEndpoints.AuctionEndpoint}/{id}/bids";
    
}