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
        // Act
        var auction = Auction.Create(DeliveryStart, Now);

        // Assert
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
        // Arrange
        var deliveryStart = DeliveryStart.AddTicks(ticksAfterFullHour);

        // Act
        var exception = Assert.Throws<DomainException>(() => Auction.Create(deliveryStart, Now));

        // Assert
        Assert.Equal(AuctionErrors.NotFullHour, exception.Code);
    }

    [Theory] // A5
    [InlineData(-1)]
    [InlineData(0)]
    public void Create_NotInFuture_Throws(int hoursFromNow)
    {
        // Arrange
        var deliveryStart = Now.AddHours(hoursFromNow);

        // Act
        var exception = Assert.Throws<DomainException>(() => Auction.Create(deliveryStart, Now));

        // Assert
        Assert.Equal(AuctionErrors.NotInFuture, exception.Code);
    }

    [Fact] // A5
    public void Create_OneTickInFuture_ReturnsAuction()
    {
        // Act
        var auction = Auction.Create(DeliveryStart, DeliveryStart.AddTicks(-1));

        // Assert
        Assert.Equal(DeliveryStart, auction.DeliveryStart);
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Create_NotUtc_Throws(DateTimeKind kind)
    {
        // Arrange
        var deliveryStart = DateTime.SpecifyKind(DeliveryStart, kind);

        // Act
        var exception = Assert.Throws<DomainException>(() => Auction.Create(deliveryStart, Now));

        // Assert
        Assert.Equal(AuctionErrors.NotUtc, exception.Code);
    }

    [Fact]
    public void Close_OpenAuction_ChangesStatusToClosed()
    {
        // Arrange
        var auction = Auction.Create(DeliveryStart, Now);

        // Act
        auction.Close();

        // Assert
        Assert.Equal(AuctionStatus.Closed, auction.Status);
    }

    [Fact] // A7
    public void Close_ClosedAuction_ThrowsAndStaysClosed()
    {
        // Arrange
        var auction = Auction.Create(DeliveryStart, Now);
        auction.Close();

        // Act
        var exception = Assert.Throws<DomainException>(auction.Close);

        // Assert
        Assert.Equal(AuctionErrors.NotOpen, exception.Code);
        Assert.Equal(AuctionStatus.Closed, auction.Status);
    }

    [Fact]
    public void Close_AuctionWithBids_KeepsBids()
    {
        // Arrange
        var auction = Auction.Create(DeliveryStart, Now);
        var bid = auction.AddBid(BidSide.Buy, "Enea", 10m, 250m, Now);

        // Act
        auction.Close();

        // Assert
        Assert.Same(bid, Assert.Single(auction.Bids));
    }

    [Fact]
    public void RecordResult_ClosedAuction_StoresResultAndChangesStatusToCleared()
    {
        // Arrange
        var auction = Auction.Create(DeliveryStart, Now);
        var sell = auction.AddBid(BidSide.Sell, "Enea", 50m, 200m, Now);
        var buy = auction.AddBid(BidSide.Buy, "Tauron", 30m, 250m, Now);
        auction.Close();

        // Act
        auction.RecordResult(200m, 30m, [(sell.Id, 30m), (buy.Id, 30m)]);

        // Assert
        Assert.Equal(AuctionStatus.Cleared, auction.Status);
        Assert.Equal(auction.Id, auction.Result!.AuctionId);
        Assert.Equal(200m, auction.Result.ClearingPrice);
        Assert.Equal(30m, auction.Result.Volume);
        Assert.Equal(
            [(auction.Id, sell.Id, 30m), (auction.Id, buy.Id, 30m)],
            auction.Result.AcceptedBids.Select(x => (x.AuctionId, x.BidId, x.AcceptedVolume)));
    }

    [Fact] // C6
    public void RecordResult_NothingTraded_ChangesStatusToClearedWithoutPrice()
    {
        // Arrange
        var auction = Auction.Create(DeliveryStart, Now);
        auction.Close();

        // Act
        auction.RecordResult(null, 0m, []);

        // Assert
        Assert.Equal(AuctionStatus.Cleared, auction.Status);
        Assert.Null(auction.Result!.ClearingPrice);
        Assert.Equal(0m, auction.Result.Volume);
        Assert.Empty(auction.Result.AcceptedBids);
    }

    [Fact]
    public void RecordResult_OpenAuction_ThrowsAndStaysOpen()
    {
        // Arrange
        var auction = Auction.Create(DeliveryStart, Now);

        // Act
        var exception = Assert.Throws<DomainException>(() => auction.RecordResult(null, 0m, []));

        // Assert
        Assert.Equal(AuctionErrors.NotClosed, exception.Code);
        Assert.Equal(AuctionStatus.Open, auction.Status);
        Assert.Null(auction.Result);
    }

    [Fact] // R1
    public void RecordResult_ClearedAuction_KeepsFirstResult()
    {
        // Arrange
        var auction = Auction.Create(DeliveryStart, Now);
        auction.Close();
        auction.RecordResult(null, 0m, []);
        var firstResult = auction.Result;

        // Act
        auction.RecordResult(200m, 30m, []);

        // Assert
        Assert.Equal(AuctionStatus.Cleared, auction.Status);
        Assert.Same(firstResult, auction.Result);
    }

    [Fact]
    public void AddBid_OpenAuction_AddsAndReturnsBid()
    {
        // Arrange
        var auction = Auction.Create(DeliveryStart, Now);

        // Act
        var bid = auction.AddBid(BidSide.Sell, "Enea", 10.5m, 250.75m, Now);

        // Assert
        Assert.Same(bid, Assert.Single(auction.Bids));
        Assert.Equal(auction.Id, bid.AuctionId);
        Assert.Equal(BidSide.Sell, bid.Side);
        Assert.Equal("Enea", bid.Participant);
        Assert.Equal(10.5m, bid.Volume);
        Assert.Equal(250.75m, bid.Price);
        Assert.Equal(Now, bid.CreatedAt);
    }

    [Fact] // A2
    public void AddBid_ClosedAuction_Throws()
    {
        // Arrange
        var auction = Auction.Create(DeliveryStart, Now);
        auction.Close();

        // Act
        var exception = Assert.Throws<DomainException>(() => auction.AddBid(BidSide.Buy, "Enea", 10m, 250m, Now));

        // Assert
        Assert.Equal(AuctionErrors.NotOpen, exception.Code);
        Assert.Empty(auction.Bids);
    }

    [Theory] // A9
    [InlineData(0)]
    [InlineData(1)]
    public void AddBid_DeliveryStarted_Throws(int hoursAfterStart)
    {
        // Arrange
        var auction = Auction.Create(DeliveryStart, Now);
        var now = DeliveryStart.AddHours(hoursAfterStart);

        // Act
        var exception = Assert.Throws<DomainException>(() => auction.AddBid(BidSide.Buy, "Enea", 10m, 250m, now));

        // Assert
        Assert.Equal(AuctionErrors.DeliveryStarted, exception.Code);
        Assert.Empty(auction.Bids);
    }

    [Fact] // A9
    public void AddBid_OneTickBeforeDelivery_AddsBid()
    {
        // Arrange
        var auction = Auction.Create(DeliveryStart, Now);

        // Act
        auction.AddBid(BidSide.Buy, "Enea", 10m, 250m, DeliveryStart.AddTicks(-1));

        // Assert
        Assert.Single(auction.Bids);
    }

    [Fact]
    public void AddBid_InvalidBid_ThrowsAndDoesNotAddBid()
    {
        // Arrange
        var auction = Auction.Create(DeliveryStart, Now);

        // Act
        var exception = Assert.Throws<DomainException>(() => auction.AddBid(BidSide.Buy, "Enea", 0m, 250m, Now));

        // Assert
        Assert.Equal(BidErrors.VolumeOutOfRange, exception.Code);
        Assert.Empty(auction.Bids);
    }
}
