using EnergyTrading.Bids.Data;
using EnergyTrading.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace EnergyTrading.Bids.Consumers;

public class AuctionClearedConsumer(BidsDbContext db) : IConsumer<AuctionCleared>
{
    public async Task Consume(ConsumeContext<AuctionCleared> context)
    {
        var message = context.Message;

        var auction = await db.Auctions.SingleOrDefaultAsync(a => a.Id == message.AuctionId, context.CancellationToken)
            ?? throw new InvalidOperationException($"Auction {message.AuctionId} does not exist.");

        auction.RecordResult(message.Price, message.Volume, message.Accepted.Select(x => (x.BidId, x.AcceptedVolume)));

        // One SaveChanges is one transaction: result, accepted bids and status are saved together or not at all.
        // No row lock is needed: if two messages for one auction are handled at once, RowVersion lets only one of them save.
        await db.SaveChangesAsync(context.CancellationToken);
    }
}
