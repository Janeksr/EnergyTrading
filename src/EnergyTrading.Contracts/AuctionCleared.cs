using MassTransit;

namespace EnergyTrading.Contracts;

// Both names are explicit, so they do not depend on the namespace: keep them unchanged.
[MessageUrn("auction-cleared")]  // message type in the envelope
[EntityName("auction-cleared")]  // exchange in RabbitMQ
public record AuctionCleared(Guid AuctionId, decimal? Price, decimal Volume, IReadOnlyList<AcceptedBidDto> Accepted);
