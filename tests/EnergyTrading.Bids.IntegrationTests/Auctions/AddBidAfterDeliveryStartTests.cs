using System.Net;
using System.Net.Http.Json;
using EnergyTrading.Bids.Domain.Enums;
using EnergyTrading.Bids.Domain.Errors;
using EnergyTrading.Bids.Endpoints.Auctions;
using EnergyTrading.Bids.IntegrationTests.Infrastructure;

namespace EnergyTrading.Bids.IntegrationTests.Auctions;

// Kept in its own class because it moves the shared fake clock,
// which would affect every other test using the same factory.
public class AddBidAfterDeliveryStartTests(BidsApiFactory factory) : IClassFixture<BidsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();
    private readonly DateTime _now = factory.Time.GetUtcNow().UtcDateTime;

    [Fact] // A9
    public async Task Post_DeliveryStarted_Returns409()
    {
        // Arrange
        var deliveryStart = _now.AddDays(1).AddHours(1);
        var auctionResponse = await _client.PostAsJsonAsync(AuctionEndpoints.AuctionEndpoint, new { deliveryStart });
        auctionResponse.EnsureSuccessStatusCode();
        var auction = await auctionResponse.Content.ReadFromJsonAsync<CreateAuctionResponse>();
        factory.Time.SetUtcNow(deliveryStart);

        // Act
        var response = await _client.PostAsJsonAsync(
            $"{AuctionEndpoints.AuctionEndpoint}/{auction!.Id}/bids",
            new { bidSide = BidSide.Sell, participant = "Seller1", volume = 100m, price = 50m });

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(AuctionErrors.DeliveryStarted, await response.ReadErrorCodeAsync());
    }
}
