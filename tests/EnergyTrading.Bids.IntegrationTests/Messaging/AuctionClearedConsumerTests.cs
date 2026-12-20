using EnergyTrading.Bids.Data;
using EnergyTrading.Bids.Domain.Entities;
using EnergyTrading.Bids.Domain.Enums;
using EnergyTrading.Bids.Domain.Errors;
using EnergyTrading.Bids.IntegrationTests.Infrastructure;
using EnergyTrading.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using BidSide = EnergyTrading.Bids.Domain.Enums.BidSide;

namespace EnergyTrading.Bids.IntegrationTests.Messaging;

public class AuctionClearedConsumerTests(BidsApiFactory factory) : IClassFixture<BidsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();
    private readonly DateTime _now = factory.Time.GetUtcNow().UtcDateTime;

    [Fact]
    public async Task Consume_ClosedAuction_StoresResultAndSetsCleared()
    {
        // Arrange
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(1));
        var sellId = await _client.AddBidAsync(auctionId, BidSide.Sell, "Seller1", volume: 100m, price: 49.99m);
        var buyId = await _client.AddBidAsync(auctionId, BidSide.Buy, "Buyer1", volume: 30.125m, price: 60m);
        await _client.AddBidAsync(auctionId, BidSide.Buy, "Buyer2", volume: 10m, price: 20m);
        await CloseAsync(auctionId);

        // Act
        var exception = await factory.ConsumeAsync(new AuctionCleared(auctionId, 49.99m, 30.125m,
            [new AcceptedBidDto(sellId, 30.125m), new AcceptedBidDto(buyId, 30.125m)]));

        // Assert
        Assert.Null(exception);
        var auction = await LoadAuctionAsync(auctionId);
        Assert.Equal(AuctionStatus.Cleared, auction.Status);
        Assert.Equal(49.99m, auction.Result!.ClearingPrice);
        Assert.Equal(30.125m, auction.Result.Volume);
        Assert.Equal(2, auction.Result.AcceptedBids.Count); // R3
        Assert.Contains(auction.Result.AcceptedBids, x => x.BidId == sellId && x.AcceptedVolume == 30.125m);
        Assert.Contains(auction.Result.AcceptedBids, x => x.BidId == buyId && x.AcceptedVolume == 30.125m);
    }

    [Fact] // C6
    public async Task Consume_NothingTraded_StoresResultWithoutPriceAndSetsCleared()
    {
        // Arrange
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(2));
        await _client.AddBidAsync(auctionId, BidSide.Sell, "Seller1", volume: 100m, price: 50m);
        await CloseAsync(auctionId);

        // Act
        var exception = await factory.ConsumeAsync(new AuctionCleared(auctionId, null, 0m, []));

        // Assert
        Assert.Null(exception);
        var auction = await LoadAuctionAsync(auctionId);
        Assert.Equal(AuctionStatus.Cleared, auction.Status);
        Assert.Null(auction.Result!.ClearingPrice);
        Assert.Equal(0m, auction.Result.Volume);
        Assert.Empty(auction.Result.AcceptedBids);
    }

    [Fact]
    public async Task Consume_OpenAuction_FailsAndChangesNothing()
    {
        // Arrange
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(3));
        var bidId = await _client.AddBidAsync(auctionId, BidSide.Sell, "Seller1", volume: 10m, price: 50m);

        // Act
        var exception = await factory.ConsumeAsync(new AuctionCleared(auctionId, 50m, 10m, [new AcceptedBidDto(bidId, 10m)]));

        // Assert
        Assert.Equal(AuctionErrors.NotClosed, Assert.IsType<DomainException>(exception).Code);
        var auction = await LoadAuctionAsync(auctionId);
        Assert.Equal(AuctionStatus.Open, auction.Status);
        Assert.Null(auction.Result);
    }

    [Fact] // R1
    public async Task Consume_ClearedAuction_KeepsFirstResult()
    {
        // Arrange
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(4));
        var sellId = await _client.AddBidAsync(auctionId, BidSide.Sell, "Seller1", volume: 10m, price: 50m);
        var buyId = await _client.AddBidAsync(auctionId, BidSide.Buy, "Buyer1", volume: 10m, price: 60m);
        await CloseAsync(auctionId);
        var firstException = await factory.ConsumeAsync(new AuctionCleared(auctionId, 50m, 10m,
            [new AcceptedBidDto(sellId, 10m), new AcceptedBidDto(buyId, 10m)]));

        // Act
        var secondException = await factory.ConsumeAsync(new AuctionCleared(auctionId, 55m, 5m, [new AcceptedBidDto(sellId, 5m)]));

        // Assert
        Assert.Null(firstException);
        Assert.Null(secondException);
        var auction = await LoadAuctionAsync(auctionId);
        Assert.Equal(AuctionStatus.Cleared, auction.Status);
        Assert.Equal(50m, auction.Result!.ClearingPrice);
        Assert.Equal(10m, auction.Result.Volume);
        Assert.Equal(2, auction.Result.AcceptedBids.Count);
        Assert.All(auction.Result.AcceptedBids, x => Assert.Equal(10m, x.AcceptedVolume));
    }

    [Fact]
    public async Task Consume_UnknownAcceptedBid_SavesNeitherResultNorStatus()
    {
        // Arrange
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(5));
        var sellId = await _client.AddBidAsync(auctionId, BidSide.Sell, "Seller1", volume: 10m, price: 50m);
        await CloseAsync(auctionId);

        // Act: the foreign key to Bids rejects the second accepted bid
        var exception = await factory.ConsumeAsync(new AuctionCleared(auctionId, 50m, 10m,
            [new AcceptedBidDto(sellId, 10m), new AcceptedBidDto(Guid.NewGuid(), 10m)]));

        // Assert
        Assert.IsType<DbUpdateException>(exception);
        var auction = await LoadAuctionAsync(auctionId);
        Assert.Equal(AuctionStatus.Closed, auction.Status);
        Assert.Null(auction.Result);
    }

    private async Task CloseAsync(Guid auctionId)
    {
        var response = await _client.CloseAuctionAsync(auctionId);
        response.EnsureSuccessStatusCode();
    }

    private async Task<Auction> LoadAuctionAsync(Guid auctionId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BidsDbContext>();

        return await db.Auctions
            .AsNoTracking()
            .Include(a => a.Result!.AcceptedBids)
            .SingleAsync(a => a.Id == auctionId);
    }
}
