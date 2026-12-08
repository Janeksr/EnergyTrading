namespace EnergyTrading.Clearing.Calculation;

public static class ClearingCalculator
{
    public static ClearingResult NoTrade { get; } = new(null, 0m, []);
    
    public static ClearingResult Calculate(IReadOnlyList<ClearingBid> buys, IReadOnlyList<ClearingBid> sells)
    {
        if (buys.Count == 0 || sells.Count == 0)
            return NoTrade;

        if (buys.Max(b => b.Price) < sells.Min(s => s.Price))
            return NoTrade;

        throw new NotImplementedException();
    }

}