using System.Net;
using System.Net.Http.Json;
using EnergyTrading.Bids.Domain.Errors;
using EnergyTrading.Bids.Endpoints.Auctions;
using EnergyTrading.Bids.IntegrationTests.Infrastructure;

namespace EnergyTrading.Bids.IntegrationTests.Auctions;

public class CloseAuctionTests(BidsApiFactory factory) : IClassFixture<BidsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();
    private readonly DateTime _now = factory.Time.GetUtcNow().UtcDateTime;

    [Fact]
    public async Task Post_OpenAuction_Returns200AndClosedStatus()
    {
        // Arrange
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(1));

        // Act
        var response = await _client.CloseAuctionAsync(auctionId);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var closeAuctionResponse = await response.Content.ReadFromJsonAsync<CloseAuctionResponse>();
        Assert.Equal("Closed", closeAuctionResponse!.Status);
    }
    
    [Fact] // A7
    public async Task Post_ClosingClosedAuction_Returns409()
    {
        // Arrange
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(2));
        var firstResponse = await _client.CloseAuctionAsync(auctionId);
        firstResponse.EnsureSuccessStatusCode();

        // Act
        var secondResponse = await _client.CloseAuctionAsync(auctionId);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
        Assert.Equal(AuctionErrors.NotOpen, await secondResponse.ReadErrorCodeAsync());
    }
    
    [Fact]
    public async Task Post_AuctionNotFound_Returns404()
    {
        // Arrange
        var auctionId = Guid.NewGuid();

        // Act
        var response = await _client.CloseAuctionAsync(auctionId);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

}
