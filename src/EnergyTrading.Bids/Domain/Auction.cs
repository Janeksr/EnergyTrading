using EnergyTrading.Bids.Domain.Enums;

namespace EnergyTrading.Bids.Domain;

public class Auction
{
    public Guid Id { get; init; }
    public DateTime DeliveryStart { get; init; }
    public AuctionStatus Status { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    private Auction(DateTime deliveryStart, AuctionStatus status)
    {
        Id = Guid.NewGuid();
        DeliveryStart = deliveryStart;
        Status = status;
    }
    
    public Auction Create(DateTime deliveryStart)
    {
        if (deliveryStart.Ticks % TimeSpan.TicksPerHour != 0)
            throw new DomainException("Delivery hour must start at a full hour.");
        
        return new Auction(deliveryStart, AuctionStatus.Open);
    }
    
    
}