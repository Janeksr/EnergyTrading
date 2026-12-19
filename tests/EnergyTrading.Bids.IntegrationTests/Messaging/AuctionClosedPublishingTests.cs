using System.Net;
using System.Net.Http.Json;
using EnergyTrading.Bids.Data;
using EnergyTrading.Bids.Domain.Enums;
using EnergyTrading.Bids.Endpoints.Auctions;
using EnergyTrading.Bids.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using BidDto = EnergyTrading.Contracts.BidDto;
using MessageBidSide = EnergyTrading.Contracts.BidSide;

namespace EnergyTrading.Bids.IntegrationTests.Messaging;

public class AuctionClosedPublishingTests(BidsApiFactory factory) : IClassFixture<BidsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();
    private readonly DateTime _now = factory.Time.GetUtcNow().UtcDateTime;

    [Fact]
    public async Task Close_AuctionWithBids_PublishesOneMessageWithEveryBid()
    {
        // Arrange
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(1));
        var sellId = await AddBidAsync(auctionId, BidSide.Sell, "Seller1", volume: 100.125m, price: 49.99m);
        var buyId = await AddBidAsync(auctionId, BidSide.Buy, "Buyer1", volume: 30m, price: 60.5m);

        // Act
        var response = await _client.CloseAuctionAsync(auctionId);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await factory.AuctionClosed.WaitForAsync(auctionId);
        var message = Assert.Single(factory.AuctionClosed.For(auctionId));
        Assert.Equal(2, message.Bids.Count);
        Assert.Contains(new BidDto(sellId, MessageBidSide.Sell, 100.125m, 49.99m, _now), message.Bids);
        Assert.Contains(new BidDto(buyId, MessageBidSide.Buy, 30m, 60.5m, _now), message.Bids);
    }

    [Fact] // A7
    public async Task Close_ClosedAuction_PublishesNothingMore()
    {
        // Arrange
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(2));
        var firstResponse = await _client.CloseAuctionAsync(auctionId);
        firstResponse.EnsureSuccessStatusCode();

        // Act
        var secondResponse = await _client.CloseAuctionAsync(auctionId);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
        await WaitForLaterMessageAsync(_now.AddDays(1).AddHours(3));
        Assert.Single(factory.AuctionClosed.For(auctionId));
    }

    [Fact]
    public async Task Close_AuctionNotFound_PublishesNothing()
    {
        // Arrange
        var auctionId = Guid.NewGuid();

        // Act
        var response = await _client.CloseAuctionAsync(auctionId);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await WaitForLaterMessageAsync(_now.AddDays(1).AddHours(4));
        Assert.Empty(factory.AuctionClosed.For(auctionId));
    }

    [Fact]
    public async Task Close_CommitFails_SavesNeitherStatusNorMessage()
    {
        // Arrange
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(5));
        factory.CommitFailure.FailNextCommit();

        // Act
        var failedResponse = await _client.CloseAuctionAsync(auctionId);
        var retryResponse = await _client.CloseAuctionAsync(auctionId);

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, failedResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, retryResponse.StatusCode); // the auction was still open
        await WaitForLaterMessageAsync(_now.AddDays(1).AddHours(6));
        Assert.Single(factory.AuctionClosed.For(auctionId)); // only from the retry
    }

    [Fact]
    public async Task Close_BidInFlight_WaitsForItAndIncludesItInMessage()
    {
        // Arrange: the same steps as BidAuction, stopped halfway, with the shared lock already held
        var auctionId = await _client.CreateAuctionAsync(_now.AddDays(1).AddHours(7));
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BidsDbContext>();
        await using var bidTransaction = await db.Database.BeginTransactionAsync();
        var auction = await db.Auctions.FindForBiddingAsync(auctionId);
        var bidSessionId = await db.Database.SqlQuery<short>($"SELECT @@SPID AS Value").SingleAsync();

        // Act: the bid is finished only after the close is seen waiting for it
        var closing = _client.CloseAuctionAsync(auctionId);
        await WaitUntilBlockedByAsync(bidSessionId);
        var bid = auction!.AddBid(BidSide.Sell, "Seller1", volume: 10m, price: 20m, _now);
        await db.SaveChangesAsync();
        await bidTransaction.CommitAsync();
        var response = await closing;

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await factory.AuctionClosed.WaitForAsync(auctionId);
        var message = Assert.Single(factory.AuctionClosed.For(auctionId));
        Assert.Equal([bid.Id], message.Bids.Select(x => x.BidId));
    }

    private async Task<Guid> AddBidAsync(Guid auctionId, BidSide side, string participant, decimal volume, decimal price)
    {
        var response = await _client.PostBidAsync(auctionId, side, participant, volume, price);
        response.EnsureSuccessStatusCode();

        var bid = await response.Content.ReadFromJsonAsync<BidAuctionResponse>();
        return bid!.Id;
    }

    // Proves that nothing was published without guessing how long to wait:
    // a message stored in the outbox earlier would have been sent before this one.
    private async Task WaitForLaterMessageAsync(DateTime deliveryStart)
    {
        var laterAuctionId = await _client.CreateAuctionAsync(deliveryStart);
        var response = await _client.CloseAuctionAsync(laterAuctionId);
        response.EnsureSuccessStatusCode();
        await factory.AuctionClosed.WaitForAsync(laterAuctionId);
    }

    private async Task WaitUntilBlockedByAsync(short sessionId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BidsDbContext>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        while (await db.Database
                   .SqlQuery<int>($"SELECT COUNT(*) AS Value FROM sys.dm_exec_requests WHERE blocking_session_id = {sessionId}")
                   .SingleAsync(timeout.Token) == 0)
        {
            await Task.Delay(20, timeout.Token);
        }
    }
}
