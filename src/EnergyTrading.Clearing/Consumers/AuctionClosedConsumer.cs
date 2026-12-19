using EnergyTrading.Clearing.Calculation;
using EnergyTrading.Contracts;
using MassTransit;

namespace EnergyTrading.Clearing.Consumers;

public class AuctionClosedConsumer : IConsumer<AuctionClosed>
{
    public async Task Consume(ConsumeContext<AuctionClosed> context)
    {
        var message = context.Message;

        var result = ClearingCalculator.Calculate(
            BidsOf(message, BidSide.Buy),
            BidsOf(message, BidSide.Sell));

        var accepted = result.Accepted
            .Select(x => new AcceptedBidDto(x.BidId, x.AcceptedVolume))
            .ToList();

        await context.Publish(new AuctionCleared(message.AuctionId, result.Price, result.Volume, accepted));
    }

    private static List<ClearingBid> BidsOf(AuctionClosed message, BidSide side) =>
        message.Bids
            .Where(x => x.Side == side)
            .Select(x => new ClearingBid(x.BidId, x.Volume, x.Price, x.CreatedAt))
            .ToList();
}
