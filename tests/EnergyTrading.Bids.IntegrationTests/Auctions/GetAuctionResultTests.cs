using System.Net;
using System.Net.Http.Json;
using EnergyTrading.Bids.Endpoints.Auctions;
using EnergyTrading.Bids.IntegrationTests.Infrastructure;
using EnergyTrading.Contracts;
using BidSide = EnergyTrading.Bids.Domain.Enums.BidSide;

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
        AssertNoResultYet(result);
    }

    [Fact]
    public async Task Get_ClearedAuction_ReturnsFullResult()
    {
        // Arrange
        var auctionId = await CreateClearedAuctionAsync(_now.AddDays(1).AddHours(3));

        // Act
        var response = await _client.GetResultAsync(auctionId);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<AuctionResultResponse>();
        Assert.Equal(auctionId, result!.AuctionId);
        Assert.Equal(AuctionResultStatus.Cleared, result.Status);
        Assert.Equal(49.99m, result.ClearingPrice);
        Assert.Equal(30.125m, result.Volume);
        Assert.Equal(
            [
                new AcceptedBidResponse("Buy", "Buyer1", 30.125m),
                new AcceptedBidResponse("Sell", "Seller1", 20m),
                new AcceptedBidResponse("Sell", "Seller2", 10.125m)
            ],
            result.AcceptedBids!);
    }

    [Fact] // R4, R5
    public async Task Get_ClearedAuction_HidesRejectedBidsAndLimitPrices()
    {
        // Arrange
        var auctionId = await CreateClearedAuctionAsync(_now.AddDays(1).AddHours(4));

        // Act
        var response = await _client.GetResultAsync(auctionId);

        // Assert: the raw body is checked, because deserialization would drop an unexpected field
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Buyer1", body);
        Assert.DoesNotContain("Buyer2", body);
        Assert.DoesNotContain("61.23", body);
        Assert.DoesNotContain("48.51", body);
    }

    [Fact] // C6
    public async Task Get_ClearedAuctionWithoutTrades_ReturnsZeroVolumeAndNoPrice()
    {
        // Arrange
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(5));
        await _client.AddBidAsync(auctionId, BidSide.Sell, "Seller1", volume: 10m, price: 50m);
        await CloseAndClearAsync(auctionId, new AuctionCleared(auctionId, null, 0m, []));

        // Act
        var response = await _client.GetResultAsync(auctionId);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<AuctionResultResponse>();
        Assert.Equal(AuctionResultStatus.Cleared, result!.Status);
        Assert.Null(result.ClearingPrice);
        Assert.Equal(0m, result.Volume);
        Assert.Empty(result.AcceptedBids!);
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
        AssertNoResultYet(result);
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

    /// <summary>Two sellers and Buyer1 trade 30.125 MWh at 49.99, the last seller only partially; Buyer2 is rejected.</summary>
    private async Task<Guid> CreateClearedAuctionAsync(DateTime deliveryStart)
    {
        var auctionId = await _client.CreateAuctionAsync(deliveryStart);
        var seller1 = await _client.AddBidAsync(auctionId, BidSide.Sell, "Seller1", volume: 20m, price: 48.51m);
        var seller2 = await _client.AddBidAsync(auctionId, BidSide.Sell, "Seller2", volume: 100m, price: 49.99m);
        var buyer1 = await _client.AddBidAsync(auctionId, BidSide.Buy, "Buyer1", volume: 30.125m, price: 61.23m);
        await _client.AddBidAsync(auctionId, BidSide.Buy, "Buyer2", volume: 10m, price: 20.17m);

        await CloseAndClearAsync(auctionId, new AuctionCleared(auctionId, 49.99m, 30.125m,
            [new AcceptedBidDto(seller1, 20m), new AcceptedBidDto(seller2, 10.125m), new AcceptedBidDto(buyer1, 30.125m)]));

        return auctionId;
    }

    private async Task CloseAndClearAsync(Guid auctionId, AuctionCleared message)
    {
        var closeResponse = await _client.CloseAuctionAsync(auctionId);
        closeResponse.EnsureSuccessStatusCode();

        var exception = await factory.ConsumeAsync(message);
        Assert.Null(exception);
    }

    private static void AssertNoResultYet(AuctionResultResponse result)
    {
        Assert.Null(result.ClearingPrice);
        Assert.Null(result.Volume);
        Assert.Null(result.AcceptedBids);
    }
}
