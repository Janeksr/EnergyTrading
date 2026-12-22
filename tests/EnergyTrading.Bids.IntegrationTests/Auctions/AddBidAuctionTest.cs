using System.Net;
using System.Net.Http.Json;
using System.Text;
using EnergyTrading.Bids.Domain.Enums;
using EnergyTrading.Bids.Domain.Errors;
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
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(1));
        var bidSide = BidSide.Sell;
        var participant = "Seller1";
        decimal volume = 100;
        decimal price = 50;

        // Act
        var response = await _client.PostAsJsonAsync(AuctionsApi.AddBidUrl(auctionId), new {  bidSide, participant, volume, price });

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Post_AuctionNotFound_Returns404()
    {
        // Arrange
        var auctionId = Guid.NewGuid();

        // Act
        var response = await _client.PostBidAsync(auctionId, BidSide.Sell, "Seller1");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact] // B8
    public async Task Post_SameParticipantTwice_Returns409()
    {
        // Arrange
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(2));
        var firstResponse = await _client.PostBidAsync(auctionId, BidSide.Sell, "Seller1");

        // Act
        var secondResponse = await _client.PostBidAsync(auctionId, BidSide.Sell, "Seller1");

        // Assert
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
        Assert.Equal(PersistenceErrors.Duplicate, await secondResponse.ReadErrorCodeAsync());
    }

    [Fact] // B8
    public async Task Post_SameParticipantOnOtherSide_Returns409()
    {
        // Arrange
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(3));
        var firstResponse = await _client.PostBidAsync(auctionId, BidSide.Sell, "Trader1");

        // Act
        var secondResponse = await _client.PostBidAsync(auctionId, BidSide.Buy, "Trader1");

        // Assert
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
        Assert.Equal(PersistenceErrors.Duplicate, await secondResponse.ReadErrorCodeAsync());
    }

    [Fact] // B8, B10
    public async Task Post_SameParticipantDifferentCaseAndSpaces_Returns409()
    {
        // Arrange
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(4));
        var firstResponse = await _client.PostBidAsync(auctionId, BidSide.Sell, "Enea");

        // Act
        var secondResponse = await _client.PostBidAsync(auctionId, BidSide.Sell, " enea ");

        // Assert
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
        Assert.Equal(PersistenceErrors.Duplicate, await secondResponse.ReadErrorCodeAsync());
    }

    [Fact] // B4
    public async Task Post_InvalidVolume_Returns400()
    {
        // Arrange
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(5));

        // Act
        var response = await _client.PostBidAsync(auctionId, BidSide.Sell, "Seller1", volume: 0);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(BidErrors.VolumeOutOfRange, await response.ReadErrorCodeAsync());
    }
    
    [Fact] // A2
    public async Task Post_BidToClosedAuction_Returns409()
    {
        // Arrange
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(6));
        var closeResponse = await _client.CloseAuctionAsync(auctionId);
        closeResponse.EnsureSuccessStatusCode();
        
        // Act
        var bidResponse = await _client.PostBidAsync(auctionId, BidSide.Sell, "Seller1");

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, bidResponse.StatusCode);
        Assert.Equal(AuctionErrors.NotOpen, await bidResponse.ReadErrorCodeAsync());
    }

    [Theory]
    [InlineData("""{ "bidSide": "Unknown", "participant": "Seller1", "volume": 10, "price": 50 }""")] // B12
    [InlineData("""{ "bidSide": 1, "participant": "Seller1", "volume": "a lot", "price": 50 }""")]
    [InlineData("""{ "bidSide": 1, """)]
    public async Task Post_UnreadableBody_Returns400(string json)
    {
        // Arrange
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var response = await _client.PostAsync(AuctionsApi.AddBidUrl(Guid.NewGuid()), content);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
