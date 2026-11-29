using EnergyTrading.Bids.Domain.Enums;
using EnergyTrading.Bids.Domain.Errors;

namespace EnergyTrading.Bids.Domain.Entities;

public class Bid
{
    private const int MaxParticipantLength = 200;
    private const decimal MaxPrice = 1_000_000m;
    private const decimal MaxVolume = 1_000_000m;
    private const int VolumeDecimals = 3;
    private const int PriceDecimals = 2;

    public Guid Id { get; init; }
    public Guid AuctionId { get; init; }
    public BidSide Side { get; init; }
    public string Participant { get; init; }
    public decimal Volume { get; init; }
    public decimal Price { get; init; }
    public DateTime CreatedAt { get; init; }

    private Bid(Guid auctionId, BidSide side, string participant, decimal volume, decimal price, DateTime createdAt)
    {
        Id = Guid.NewGuid();
        AuctionId = auctionId;
        Side = side;
        Participant = participant;
        Volume = volume;
        Price = price;
        CreatedAt = createdAt;
    }

    internal static Bid Create(Guid auctionId, BidSide side, string participant, decimal volume, decimal price, DateTime createdAt)
    {
        if (!Enum.IsDefined(side))
            throw new DomainException(BidErrors.InvalidSide, "Side must be Buy or Sell.");

        if (string.IsNullOrWhiteSpace(participant))
            throw new DomainException(BidErrors.ParticipantEmpty, "Participant name is required.");

        participant = participant.Trim();

        if (participant.Length > MaxParticipantLength)
            throw new DomainException(BidErrors.ParticipantTooLong, "Participant name can have at most 200 characters.");

        if (volume is <= 0 or > MaxVolume)
            throw new DomainException(BidErrors.VolumeOutOfRange, "Volume must be greater than 0 and at most 1 000 000 MWh.");

        if (decimal.Round(volume, VolumeDecimals) != volume)
            throw new DomainException(BidErrors.VolumeTooPrecise, "Volume can have at most 3 decimal places.");

        if (price <= 0)
            throw new DomainException(BidErrors.PriceNotPositive, "Price must be greater than 0.");

        if (price > MaxPrice)
            throw new DomainException(BidErrors.PriceTooHigh, "Price can be at most 1 000 000 PLN/MWh.");

        if (decimal.Round(price, PriceDecimals) != price)
            throw new DomainException(BidErrors.PriceTooPrecise, "Price can have at most 2 decimal places.");

        return new Bid(auctionId, side, participant, volume, price, createdAt);
    }
}
