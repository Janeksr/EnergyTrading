namespace EnergyTrading.Contracts;

public record BidDto(Guid BidId, BidSide Side, decimal Volume, decimal Price, DateTime CreatedAt);
