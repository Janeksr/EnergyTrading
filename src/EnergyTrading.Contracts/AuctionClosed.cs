using MassTransit;

namespace EnergyTrading.Contracts;

// The URN, not the namespace, identifies the message: keep it unchanged.
[MessageUrn("auction-closed")]
public record AuctionClosed(Guid AuctionId, IReadOnlyList<BidDto> Bids);
