namespace EnergyTrading.Bids.Domain.Entities;

public class AcceptedBid
{
    public Guid BidId { get; init; }
    public Guid AuctionId { get; init; }
    public decimal AcceptedVolume { get; init; }

    internal AcceptedBid(Guid bidId, Guid auctionId, decimal acceptedVolume)
    {
        BidId = bidId;
        AuctionId = auctionId;
        AcceptedVolume = acceptedVolume;
    }
}
