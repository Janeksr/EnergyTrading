using MassTransit;

namespace EnergyTrading.Contracts;

// Both names are explicit, so they do not depend on the namespace: keep them unchanged.
[MessageUrn("auction-closed")]  // message type in the envelope
[EntityName("auction-closed")]  // exchange in RabbitMQ
public record AuctionClosed(Guid AuctionId, IReadOnlyList<BidDto> Bids);
