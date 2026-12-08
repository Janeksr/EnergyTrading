namespace EnergyTrading.Clearing.Calculation;

public record ClearingBid(Guid BidId, decimal Volume, decimal Price, DateTime CreatedAt);