using MassTransit;

namespace EnergyTrading.Contracts;

// The URN, not the namespace, identifies the message: keep it unchanged.
[MessageUrn("auction-cleared")]
public record AuctionCleared(Guid AuctionId, decimal? Price, decimal Volume, IReadOnlyList<AcceptedBidDto> Accepted);
