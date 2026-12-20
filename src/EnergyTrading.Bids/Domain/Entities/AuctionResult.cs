namespace EnergyTrading.Bids.Domain.Entities;

public class AuctionResult
{
    private readonly List<AcceptedBid> _acceptedBids = [];

    public Guid AuctionId { get; init; }
    public decimal? ClearingPrice { get; init; }
    public decimal Volume { get; init; }
    public IReadOnlyCollection<AcceptedBid> AcceptedBids => _acceptedBids.AsReadOnly();

    private AuctionResult(Guid auctionId, decimal? clearingPrice, decimal volume)
    {
        AuctionId = auctionId;
        ClearingPrice = clearingPrice;
        Volume = volume;
    }

    internal static AuctionResult Create(Guid auctionId, decimal? clearingPrice, decimal volume, IEnumerable<(Guid BidId, decimal Volume)> accepted)
    {
        var result = new AuctionResult(auctionId, clearingPrice, volume);
        result._acceptedBids.AddRange(accepted.Select(x => new AcceptedBid(x.BidId, auctionId, x.Volume)));

        return result;
    }
}
