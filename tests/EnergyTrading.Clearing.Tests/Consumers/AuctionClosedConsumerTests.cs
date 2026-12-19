using EnergyTrading.Clearing.Consumers;
using EnergyTrading.Contracts;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace EnergyTrading.Clearing.Tests.Consumers;

public class AuctionClosedConsumerTests
{
    private static readonly DateTime CreatedAt = new(2030, 1, 15, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Consume_MatchingBids_PublishesClearingResult()
    {
        // Arrange
        var buy = Bid(BidSide.Buy, price: 120m, volume: 80m);
        var sell = Bid(BidSide.Sell, price: 100m, volume: 50m);
        var message = new AuctionClosed(Guid.NewGuid(), [buy, sell]);

        // Act
        var cleared = await ConsumeAsync(message);

        // Assert
        Assert.Equal(message.AuctionId, cleared.AuctionId);
        Assert.Equal(100m, cleared.Price);
        Assert.Equal(50m, cleared.Volume);
        Assert.Equal(2, cleared.Accepted.Count);
        Assert.Contains(new AcceptedBidDto(buy.BidId, 50m), cleared.Accepted);
        Assert.Contains(new AcceptedBidDto(sell.BidId, 50m), cleared.Accepted);
    }

    [Fact] // C2
    public async Task Consume_SellsWithSamePrice_AcceptsEarlierSell()
    {
        // Arrange
        var buy = Bid(BidSide.Buy, price: 120m, volume: 50m);
        var laterSell = Bid(BidSide.Sell, price: 100m, volume: 50m, createdAt: CreatedAt.AddTicks(1));
        var earlierSell = Bid(BidSide.Sell, price: 100m, volume: 50m, createdAt: CreatedAt);
        var message = new AuctionClosed(Guid.NewGuid(), [buy, laterSell, earlierSell]);

        // Act
        var cleared = await ConsumeAsync(message);

        // Assert
        Assert.Contains(new AcceptedBidDto(earlierSell.BidId, 50m), cleared.Accepted);
        Assert.DoesNotContain(cleared.Accepted, x => x.BidId == laterSell.BidId);
    }

    [Fact] // C6
    public async Task Consume_NoBids_PublishesResultWithoutPrice()
    {
        // Arrange
        var message = new AuctionClosed(Guid.NewGuid(), []);

        // Act
        var cleared = await ConsumeAsync(message);

        // Assert
        Assert.Equal(message.AuctionId, cleared.AuctionId);
        Assert.Null(cleared.Price);
        Assert.Equal(0m, cleared.Volume);
        Assert.Empty(cleared.Accepted);
    }

    // Sends the message through an in-memory bus and returns what the consumer published.
    private static async Task<AuctionCleared> ConsumeAsync(AuctionClosed message)
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(x => x.AddConsumer<AuctionClosedConsumer>())
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await harness.Bus.Publish(message);

        Assert.True(await harness.Consumed.Any<AuctionClosed>(x => x.Exception is null));
        Assert.True(await harness.Published.Any<AuctionCleared>());
        return harness.Published.Select<AuctionCleared>().Single().Context.Message;
    }

    private static BidDto Bid(BidSide side, decimal price, decimal volume, DateTime? createdAt = null)
        => new(Guid.NewGuid(), side, volume, price, createdAt ?? CreatedAt);
}
