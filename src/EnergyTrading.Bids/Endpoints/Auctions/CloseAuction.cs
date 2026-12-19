using EnergyTrading.Bids.Data;
using EnergyTrading.Bids.Domain.Entities;
using EnergyTrading.Contracts;
using MassTransit;
using Microsoft.AspNetCore.Http.HttpResults;
using BidSide = EnergyTrading.Bids.Domain.Enums.BidSide;
using MessageBidSide = EnergyTrading.Contracts.BidSide;

namespace EnergyTrading.Bids.Endpoints.Auctions;

public record CloseAuctionResponse(Guid Id, string Status);

public static class CloseAuction
{
    public static async Task<Results<Ok<CloseAuctionResponse>, NotFound>> Handle(Guid auctionId, BidsDbContext db, IPublishEndpoint publisher, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var auction = await db.Auctions.FindForClosingAsync(auctionId, ct);
        if (auction is null)
            return TypedResults.NotFound();

        await db.Entry(auction).Collection(a => a.Bids).LoadAsync(ct);

        auction.Close();

        await publisher.Publish(new AuctionClosed(auction.Id, auction.Bids.Select(ToDto).ToList()), ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return TypedResults.Ok(new CloseAuctionResponse(auction.Id, auction.Status.ToString()));
    }

    private static BidDto ToDto(Bid bid) =>
        new(bid.Id, ToMessageSide(bid.Side), bid.Volume, bid.Price, bid.CreatedAt);

    private static MessageBidSide ToMessageSide(BidSide side) => side switch
    {
        BidSide.Buy => MessageBidSide.Buy,
        BidSide.Sell => MessageBidSide.Sell,
        _ => throw new NotSupportedException($"Bid side {side} has no counterpart in the message.")
    };
}
