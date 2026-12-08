namespace EnergyTrading.Clearing.Calculation;

public static class ClearingCalculator
{
    public static ClearingResult Calculate(IReadOnlyList<ClearingBid> buys, IReadOnlyList<ClearingBid> sells)
    {
        // C1, C2: best price first; ties by submission time, then by bid id.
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

        // C3: match while the buyer pays at least what the seller asks.
        while (b < sortedBuys.Length && s < sortedSells.Length && sortedBuys[b].Price >= sortedSells[s].Price)
        {
            // C4: the bid with less volume left is filled, the other one only partially.
            var volume = Math.Min(sortedBuys[b].Volume - buyAccepted[b], sortedSells[s].Volume - sellAccepted[s]);

            buyAccepted[b] += volume;
            sellAccepted[s] += volume;
            tradedVolume += volume;

            // C5: everyone trades at the price of the last accepted sell bid.
            clearingPrice = sortedSells[s].Price;

            if (buyAccepted[b] == sortedBuys[b].Volume)
                b++;
            if (sellAccepted[s] == sortedSells[s].Volume)
                s++;
        }

        // C6: when nothing matched, the price stays null, the volume 0 and the list empty.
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
