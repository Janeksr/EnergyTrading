using EnergyTrading.Bids.Domain.Enums;

namespace EnergyTrading.Bids.Domain;

public class Auction
{
    public Guid Id { get; init; }
    public DateTime DeliveryStart { get; init; }
    public AuctionStatus Status { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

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

    public void Close()
    {
        if (Status != AuctionStatus.Open)
            throw new DomainException(AuctionErrors.NotOpen, "Cannot close auction which is not open.");

        Status = AuctionStatus.Closed;
    }
}