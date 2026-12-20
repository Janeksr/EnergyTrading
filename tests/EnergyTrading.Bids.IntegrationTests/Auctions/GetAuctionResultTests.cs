using System.Net;
using System.Net.Http.Json;
using EnergyTrading.Bids.Endpoints.Auctions;
using EnergyTrading.Bids.IntegrationTests.Infrastructure;
using EnergyTrading.Contracts;

namespace EnergyTrading.Bids.IntegrationTests.Auctions;

public class GetAuctionResultTests(BidsApiFactory factory) : IClassFixture<BidsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();
    private readonly DateTime _now = factory.Time.GetUtcNow().UtcDateTime;

    [Fact]
    public async Task Get_ClosedAuction_ReturnsClearingInProgress()
    {
        // Arrange
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(1));
        var closeResponse = await _client.CloseAuctionAsync(auctionId);
        closeResponse.EnsureSuccessStatusCode();

        // Act
        var response = await _client.GetResultAsync(auctionId);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<AuctionResultResponse>();
        Assert.Equal(auctionId, result!.AuctionId);
        Assert.Equal(AuctionResultStatus.ClearingInProgress, result.Status);
    }

    [Fact]
    public async Task Get_ClearedAuction_ReturnsCleared()
    {
        // Arrange
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(3));
        var closeResponse = await _client.CloseAuctionAsync(auctionId);
        closeResponse.EnsureSuccessStatusCode();
        var exception = await factory.ConsumeAsync(new AuctionCleared(auctionId, null, 0m, []));
        Assert.Null(exception);

        // Act
        var response = await _client.GetResultAsync(auctionId);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<AuctionResultResponse>();
        Assert.Equal(auctionId, result!.AuctionId);
        Assert.Equal(AuctionResultStatus.Cleared, result.Status);
    }

    [Fact] // A3
    public async Task Get_OpenAuction_ReturnsOpen()
    {
        // Arrange
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(2));

        // Act
        var response = await _client.GetResultAsync(auctionId);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<AuctionResultResponse>();
        Assert.Equal(AuctionResultStatus.Open, result!.Status);
    }

    [Fact]
    public async Task Get_AuctionNotFound_Returns404()
    {
        // Arrange
        var auctionId = Guid.NewGuid();

        // Act
        var response = await _client.GetResultAsync(auctionId);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
