namespace EnergyTrading.Clearing.Calculation;

public record ClearingResult(decimal? Price, decimal Volume, IReadOnlyList<AcceptedBid> Accepted);