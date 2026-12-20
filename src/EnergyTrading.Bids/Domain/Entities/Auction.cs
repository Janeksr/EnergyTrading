using EnergyTrading.Bids.Domain.Enums;
using EnergyTrading.Bids.Domain.Errors;

namespace EnergyTrading.Bids.Domain.Entities;

public class Auction
{
    private readonly List<Bid> _bids = [];

    public Guid Id { get; init; }
    public DateTime DeliveryStart { get; init; }
    public AuctionStatus Status { get; private set; }
    public byte[] RowVersion { get; private set; } = [];
    public IReadOnlyCollection<Bid> Bids => _bids.AsReadOnly();
    public AuctionResult? Result { get; private set; }

    private Auction(DateTime deliveryStart)
    {
        Id = Guid.NewGuid();
        DeliveryStart = deliveryStart;
        Status = AuctionStatus.Open;
    }

    public static Auction Create(DateTime deliveryStart, DateTime now)
    {
        if (deliveryStart.Ticks % TimeSpan.TicksPerHour != 0)
            throw new DomainException(AuctionErrors.NotFullHour, "Delivery hour must start at a full hour.");

        if (deliveryStart.Kind != DateTimeKind.Utc)
            throw new DomainException(AuctionErrors.NotUtc, "Delivery start must be in UTC.");

        if (deliveryStart <= now)
            throw new DomainException(AuctionErrors.NotInFuture, "Delivery hour must start in the future.");

        return new Auction(deliveryStart);
    }

    public Bid AddBid(BidSide side, string participant, decimal volume, decimal price, DateTime now)
    {
        if (Status != AuctionStatus.Open)
            throw new DomainException(AuctionErrors.NotOpen, "Cannot add bid to auction which is not open.");

        if (now >= DeliveryStart)
            throw new DomainException(AuctionErrors.DeliveryStarted, "Cannot add bid after the delivery hour has started.");

        var bid = Bid.Create(Id, side, participant, volume, price, now);
        _bids.Add(bid);

        return bid;
    }

    public void Close()
    {
        if (Status != AuctionStatus.Open)
            throw new DomainException(AuctionErrors.NotOpen, "Cannot close auction which is not open.");

        Status = AuctionStatus.Closed;
    }

    public void RecordResult(decimal? clearingPrice, decimal volume, IEnumerable<(Guid BidId, decimal Volume)> accepted)
    {
        // The same result can be delivered more than once; the first one stays.
        if (Status == AuctionStatus.Cleared)
            return;

        if (Status != AuctionStatus.Closed)
            throw new DomainException(AuctionErrors.NotClosed, "Cannot record the result of an auction which is not closed.");

        Result = AuctionResult.Create(Id, clearingPrice, volume, accepted);
        Status = AuctionStatus.Cleared;
    }
}