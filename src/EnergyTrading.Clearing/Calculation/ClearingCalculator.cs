namespace EnergyTrading.Clearing.Calculation;

public static class ClearingCalculator
{
    public static ClearingResult Calculate(IReadOnlyList<ClearingBid> buys, IReadOnlyList<ClearingBid> sells)
    {
        var sortedBuys = buys
            .OrderByDescending(b => b.Price)
            .ThenBy(b => b.CreatedAt)
            .ThenBy(b => b.BidId)
            .ToArray();
        
        var sortedSells = sells
            .OrderBy(s => s.Price)
            .ThenBy(s => s.CreatedAt)
            .ThenBy(s => s.BidId)
            .ToArray();

        var buyAccepted = new decimal[sortedBuys.Length];
        var sellAccepted = new decimal[sortedSells.Length];
        var tradedVolume = 0m;
        decimal? clearingPrice = null;

        var b = 0;
        var s = 0;

        while (b < sortedBuys.Length && s < sortedSells.Length && sortedBuys[b].Price >= sortedSells[s].Price)
        {
            var volume = Math.Min(sortedBuys[b].Volume - buyAccepted[b], sortedSells[s].Volume - sellAccepted[s]);

            buyAccepted[b] += volume;
            sellAccepted[s] += volume;
            tradedVolume += volume;

            clearingPrice = sortedSells[s].Price;

            if (buyAccepted[b] == sortedBuys[b].Volume)
                b++;
            if (sellAccepted[s] == sortedSells[s].Volume)
                s++;
        }

        var accepted = ToAccepted(sortedBuys, buyAccepted)
            .Concat(ToAccepted(sortedSells, sellAccepted))
            .ToList();

        return new ClearingResult(clearingPrice, tradedVolume, accepted);
    }

    private static IEnumerable<AcceptedBid> ToAccepted(ClearingBid[] bids, decimal[] acceptedVolumes) =>
        bids.Zip(acceptedVolumes)
            .Where(x => x.Second > 0)
            .Select(x => new AcceptedBid(x.First.BidId, x.Second));
}
