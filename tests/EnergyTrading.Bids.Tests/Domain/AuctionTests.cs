using EnergyTrading.Bids.Domain.Entities;
using EnergyTrading.Bids.Domain.Enums;
using EnergyTrading.Bids.Domain.Errors;

namespace EnergyTrading.Bids.Tests.Domain;

public class AuctionTests
{
    private static readonly DateTime Now = new(2030, 1, 15, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime DeliveryStart = Now.AddHours(6);

    [Fact]
    public void Create_FullHourInFuture_ReturnsOpenAuction()
    {
        var auction = Auction.Create(DeliveryStart, Now);

        Assert.NotEqual(Guid.Empty, auction.Id);
        Assert.Equal(DeliveryStart, auction.DeliveryStart);
        Assert.Equal(AuctionStatus.Open, auction.Status);
    }

    [Theory] // A4
    [InlineData(30 * TimeSpan.TicksPerMinute)]
    [InlineData(TimeSpan.TicksPerSecond)]
    [InlineData(1)]
    public void Create_NotFullHour_Throws(long ticksAfterFullHour)
    {
        var deliveryStart = DeliveryStart.AddTicks(ticksAfterFullHour);

        var exception = Assert.Throws<DomainException>(() => Auction.Create(deliveryStart, Now));

        Assert.Equal(AuctionErrors.NotFullHour, exception.Code);
    }

    [Theory] // A5
    [InlineData(-1)]
    [InlineData(0)]
    public void Create_NotInFuture_Throws(int hoursFromNow)
    {
        var deliveryStart = Now.AddHours(hoursFromNow);

        var exception = Assert.Throws<DomainException>(() => Auction.Create(deliveryStart, Now));

        Assert.Equal(AuctionErrors.NotInFuture, exception.Code);
    }

    [Fact] // A5
    public void Create_OneTickInFuture_ReturnsAuction()
    {
        var auction = Auction.Create(DeliveryStart, DeliveryStart.AddTicks(-1));

        Assert.Equal(DeliveryStart, auction.DeliveryStart);
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Create_NotUtc_Throws(DateTimeKind kind)
    {
        var deliveryStart = DateTime.SpecifyKind(DeliveryStart, kind);

        var exception = Assert.Throws<DomainException>(() => Auction.Create(deliveryStart, Now));

        Assert.Equal(AuctionErrors.NotUtc, exception.Code);
    }

    [Fact]
    public void Close_OpenAuction_ChangesStatusToClosed()
    {
        var auction = Auction.Create(DeliveryStart, Now);

        auction.Close();

        Assert.Equal(AuctionStatus.Closed, auction.Status);
    }

    [Fact] // A7
    public void Close_ClosedAuction_ThrowsAndStaysClosed()
    {
        var auction = Auction.Create(DeliveryStart, Now);
        auction.Close();

        var exception = Assert.Throws<DomainException>(auction.Close);

        Assert.Equal(AuctionErrors.NotOpen, exception.Code);
        Assert.Equal(AuctionStatus.Closed, auction.Status);
    }
}
