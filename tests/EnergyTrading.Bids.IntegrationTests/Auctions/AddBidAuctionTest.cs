using System.Net;
using System.Net.Http.Json;
using EnergyTrading.Bids.Domain.Enums;
using EnergyTrading.Bids.Domain.Errors;
using EnergyTrading.Bids.Endpoints.Auctions;
using EnergyTrading.Bids.ErrorHandling;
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

    [Fact]
    public async Task Post_AuctionNotFound_Returns404()
    {
        // Arrange
        var auctionId = Guid.NewGuid();

        // Act
        var response = await PostBid(auctionId, BidSide.Sell, "Seller1");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact] // B8
    public async Task Post_SameParticipantTwice_Returns409()
    {
        // Arrange
        var auctionId = await CreateValidAuction(2);
        var firstResponse = await PostBid(auctionId, BidSide.Sell, "Seller1");

        // Act
        var secondResponse = await PostBid(auctionId, BidSide.Sell, "Seller1");

        // Assert
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
        Assert.Equal(PersistenceErrors.Duplicate, await secondResponse.ReadErrorCodeAsync());
    }

    [Fact] // B8
    public async Task Post_SameParticipantOnOtherSide_Returns409()
    {
        // Arrange
        var auctionId = await CreateValidAuction(3);
        var firstResponse = await PostBid(auctionId, BidSide.Sell, "Trader1");

        // Act
        var secondResponse = await PostBid(auctionId, BidSide.Buy, "Trader1");

        // Assert
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
        Assert.Equal(PersistenceErrors.Duplicate, await secondResponse.ReadErrorCodeAsync());
    }

    [Fact] // B8, B10
    public async Task Post_SameParticipantDifferentCaseAndSpaces_Returns409()
    {
        // Arrange
        var auctionId = await CreateValidAuction(4);
        var firstResponse = await PostBid(auctionId, BidSide.Sell, "Enea");

        // Act
        var secondResponse = await PostBid(auctionId, BidSide.Sell, " enea ");

        // Assert
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
        Assert.Equal(PersistenceErrors.Duplicate, await secondResponse.ReadErrorCodeAsync());
    }

    [Fact] // B4
    public async Task Post_InvalidVolume_Returns400()
    {
        // Arrange
        var auctionId = await CreateValidAuction(5);

        // Act
        var response = await PostBid(auctionId, BidSide.Sell, "Seller1", volume: 0);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(BidErrors.VolumeOutOfRange, await response.ReadErrorCodeAsync());
    }

    private async Task<Guid> CreateValidAuction(int hour)
    {
        var deliveryStart = _now.AddDays(1).AddHours(hour);
        var jsonResponse = await _client.PostAsJsonAsync(AuctionEndpoints.AuctionEndpoint, new { deliveryStart });
        jsonResponse.EnsureSuccessStatusCode();

        var response = await jsonResponse.Content.ReadFromJsonAsync<CreateAuctionResponse>();
        return response!.Id;
    }

    private Task<HttpResponseMessage> PostBid(Guid auctionId, BidSide bidSide, string participant, decimal volume = 100, decimal price = 50)
        => _client.PostAsJsonAsync(AddBidUrl(auctionId), new { bidSide, participant, volume, price });

    private static string AddBidUrl(Guid id) => $"{AuctionEndpoints.AuctionEndpoint}/{id}/bids";

}
