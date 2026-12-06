using EnergyTrading.Bids.Domain.Entities;
using EnergyTrading.Bids.Domain.Enums;
using EnergyTrading.Bids.Domain.Errors;

namespace EnergyTrading.Bids.Tests.Domain;

public class BidTests
{
    private static readonly Guid AuctionId = Guid.NewGuid();
    private static readonly DateTime CreatedAt = new(2030, 1, 15, 12, 0, 0, DateTimeKind.Utc);

    public static TheoryData<decimal> ValidVolumes => [0.001m, 1.5000m, 1_000_000m];
    public static TheoryData<decimal> VolumesOutOfRange => [-1m, 0m, 1_000_000.001m];
    public static TheoryData<decimal> ValidPrices => [0.01m, 1.5000m, 1_000_000m];
    public static TheoryData<decimal> NotPositivePrices => [-1m, 0m];

    [Theory]
    [InlineData(BidSide.Buy)]
    [InlineData(BidSide.Sell)]
    public void Create_ValidData_ReturnsBid(BidSide side)
    {
        // Act
        var bid = Bid.Create(AuctionId, side, "Enea", 10.5m, 250.75m, CreatedAt);

        // Assert
        Assert.NotEqual(Guid.Empty, bid.Id);
        Assert.Equal(AuctionId, bid.AuctionId);
        Assert.Equal(side, bid.Side);
        Assert.Equal("Enea", bid.Participant);
        Assert.Equal(10.5m, bid.Volume);
        Assert.Equal(250.75m, bid.Price);
        Assert.Equal(CreatedAt, bid.CreatedAt);
    }

    [Theory] // B4, B5
    [MemberData(nameof(ValidVolumes))]
    public void Create_ValidVolume_ReturnsBid(decimal volume)
    {
        // Act
        var bid = CreateBid(volume: volume);

        // Assert
        Assert.Equal(volume, bid.Volume);
    }

    [Theory] // B4
    [MemberData(nameof(VolumesOutOfRange))]
    public void Create_VolumeOutOfRange_Throws(decimal volume)
    {
        // Act & Assert
        AssertError(BidErrors.VolumeOutOfRange, () => CreateBid(volume: volume));
    }

    [Fact] // B5
    public void Create_VolumeWithFourDecimals_Throws()
    {
        // Act & Assert
        AssertError(BidErrors.VolumeTooPrecise, () => CreateBid(volume: 0.0001m));
    }

    [Theory] // B6, B7
    [MemberData(nameof(ValidPrices))]
    public void Create_ValidPrice_ReturnsBid(decimal price)
    {
        // Act
        var bid = CreateBid(price: price);

        // Assert
        Assert.Equal(price, bid.Price);
    }

    [Theory] // B6
    [MemberData(nameof(NotPositivePrices))]
    public void Create_NotPositivePrice_Throws(decimal price)
    {
        // Act & Assert
        AssertError(BidErrors.PriceNotPositive, () => CreateBid(price: price));
    }

    [Fact] // B6
    public void Create_PriceAboveMaximum_Throws()
    {
        // Act & Assert
        AssertError(BidErrors.PriceTooHigh, () => CreateBid(price: 1_000_000.01m));
    }

    [Fact] // B7
    public void Create_PriceWithThreeDecimals_Throws()
    {
        // Act & Assert
        AssertError(BidErrors.PriceTooPrecise, () => CreateBid(price: 1.001m));
    }

    [Fact] // B10
    public void Create_ParticipantWithOuterSpaces_TrimsName()
    {
        // Act
        var bid = CreateBid(participant: "  Enea Trading ");

        // Assert
        Assert.Equal("Enea Trading", bid.Participant);
    }

    [Theory] // B11
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyParticipant_Throws(string? participant)
    {
        // Act & Assert
        AssertError(BidErrors.ParticipantEmpty, () => CreateBid(participant: participant!));
    }

    [Fact] // B11
    public void Create_ParticipantWith201Characters_Throws()
    {
        // Act & Assert
        AssertError(BidErrors.ParticipantTooLong, () => CreateBid(participant: new string('x', 201)));
    }

    [Theory] // B11
    [InlineData("")]
    [InlineData("  ")]
    public void Create_ParticipantWith200Characters_ReturnsBid(string outerSpaces)
    {
        // Arrange
        var name = new string('x', 200);

        // Act
        var bid = CreateBid(participant: outerSpaces + name + outerSpaces);

        // Assert
        Assert.Equal(name, bid.Participant);
    }

    [Fact] // B12
    public void Create_UndefinedSide_Throws()
    {
        // Act & Assert
        AssertError(BidErrors.InvalidSide, () => CreateBid(side: (BidSide)7));
    }

    private static Bid CreateBid(
        BidSide side = BidSide.Buy,
        string participant = "Enea",
        decimal volume = 10m,
        decimal price = 250m)
        => Bid.Create(AuctionId, side, participant, volume, price, CreatedAt);

    private static void AssertError(string code, Action action)
    {
        var exception = Assert.Throws<DomainException>(action);

        Assert.Equal(code, exception.Code);
    }
}
