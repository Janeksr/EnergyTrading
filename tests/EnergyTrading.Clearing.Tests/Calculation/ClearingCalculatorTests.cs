using EnergyTrading.Clearing.Calculation;

namespace EnergyTrading.Clearing.Tests.Calculation;

public class ClearingCalculatorTests
{
    private static readonly DateTime CreatedAt = new(2030, 1, 15, 12, 0, 0, DateTimeKind.Utc);
    
    [Fact] // C6
    public void Calculate_NoBids_ReturnsNoTrade()
    {
        // Arrange & Act
        var result = ClearingCalculator.Calculate([], []);

        // Assert
        AssertNoTrade(result);
    }
    
    [Fact] // C6
    public void Calculate_NoBuys_ReturnsNoTrade()
    {
        // Arrange
        ClearingBid[] buys = [];
        ClearingBid[] sells = [Bid()];
        
        // Act
        var result = ClearingCalculator.Calculate(buys, sells);

        // Assert
        AssertNoTrade(result);
    }
    
    [Fact] // C6
    public void Calculate_NoSells_ReturnsNoTrade()
    {
        // Arrange
        ClearingBid[] buys = [Bid()];
        ClearingBid[] sells = [];
        
        // Act
        var result = ClearingCalculator.Calculate(buys, sells);

        // Assert
        AssertNoTrade(result);
    }
    
    [Fact] // C6
    public void Calculate_BuyPriceBelowSellPrice_ReturnsNoTrade()
    {
        // Arrange
        ClearingBid[] buys = [Bid(30m), Bid(40m)];
        ClearingBid[] sells = [Bid(100m), Bid(110m)];
        
        // Act
        var result = ClearingCalculator.Calculate(buys, sells);

        // Assert
        AssertNoTrade(result);
    }

    [Fact] // C3, C5
    public void Calculate_SingleMatchingPair_TradesAtSellPrice()
    {
        // Arrange
        var buy = Bid(price: 120m, volume: 100m);
        var sell = Bid(price: 100m, volume: 100m);

        // Act
        var result = ClearingCalculator.Calculate([buy], [sell]);

        // Assert
        Assert.Equal(100m, result.Price);
        Assert.Equal(100m, result.Volume);
        AssertAccepted(result, new(buy.BidId, 100m), new(sell.BidId, 100m));
    }

    [Fact] // C4
    public void Calculate_SellVolumeLargerThanBuy_AcceptsSellPartially()
    {
        // Arrange
        var buy = Bid(price: 120m, volume: 80m);
        var sell = Bid(price: 100m, volume: 100m);

        // Act
        var result = ClearingCalculator.Calculate([buy], [sell]);

        // Assert
        Assert.Equal(100m, result.Price);
        Assert.Equal(80m, result.Volume);
        AssertAccepted(result, new(buy.BidId, 80m), new(sell.BidId, 80m));
    }

    [Fact] // C4, C5
    public void Calculate_BuyMatchesTwoSells_TradesAtLastAcceptedSellPrice()
    {
        // Arrange
        var buy = Bid(price: 130m, volume: 80m);
        var cheapSell = Bid(price: 100m, volume: 50m);
        var expensiveSell = Bid(price: 120m, volume: 50m);

        // Act
        var result = ClearingCalculator.Calculate([buy], [cheapSell, expensiveSell]);

        // Assert
        Assert.Equal(120m, result.Price);
        Assert.Equal(80m, result.Volume);
        AssertAccepted(result, new(buy.BidId, 80m), new(cheapSell.BidId, 50m), new(expensiveSell.BidId, 30m));
    }

    [Fact] // C4
    public void Calculate_SellMatchesTwoBuys_SplitsSellBetweenThem()
    {
        // Arrange
        var highBuy = Bid(price: 130m, volume: 60m);
        var lowBuy = Bid(price: 120m, volume: 60m);
        var sell = Bid(price: 100m, volume: 100m);

        // Act
        var result = ClearingCalculator.Calculate([highBuy, lowBuy], [sell]);

        // Assert
        Assert.Equal(100m, result.Price);
        Assert.Equal(100m, result.Volume);
        AssertAccepted(result, new(highBuy.BidId, 60m), new(lowBuy.BidId, 40m), new(sell.BidId, 100m));
    }

    [Fact] // C3, R3
    public void Calculate_PricesStopCrossing_StopsMatchingAndRejectsTheRest()
    {
        // Arrange
        var highBuy = Bid(price: 130m, volume: 100m);
        var lowBuy = Bid(price: 90m, volume: 100m);
        var cheapSell = Bid(price: 100m, volume: 100m);
        var expensiveSell = Bid(price: 110m, volume: 100m);

        // Act
        var result = ClearingCalculator.Calculate([highBuy, lowBuy], [cheapSell, expensiveSell]);

        // Assert
        Assert.Equal(100m, result.Price);
        Assert.Equal(100m, result.Volume);
        AssertAccepted(result, new(highBuy.BidId, 100m), new(cheapSell.BidId, 100m));
    }

    [Fact] // C1
    public void Calculate_SellsInAnyOrder_MatchesCheapestSellFirst()
    {
        // Arrange
        var buy = Bid(price: 120m, volume: 100m);
        var expensiveSell = Bid(price: 110m, volume: 100m);
        var cheapSell = Bid(price: 100m, volume: 100m);

        // Act
        var result = ClearingCalculator.Calculate([buy], [expensiveSell, cheapSell]);

        // Assert
        Assert.Equal(100m, result.Price);
        AssertAccepted(result, new(buy.BidId, 100m), new(cheapSell.BidId, 100m));
    }

    [Fact] // C1
    public void Calculate_BuysInAnyOrder_MatchesMostExpensiveBuyFirst()
    {
        // Arrange
        var lowBuy = Bid(price: 105m, volume: 100m);
        var highBuy = Bid(price: 120m, volume: 100m);
        var sell = Bid(price: 100m, volume: 100m);

        // Act
        var result = ClearingCalculator.Calculate([lowBuy, highBuy], [sell]);

        // Assert
        Assert.Equal(100m, result.Price);
        AssertAccepted(result, new(highBuy.BidId, 100m), new(sell.BidId, 100m));
    }

    [Fact] // C2
    public void Calculate_SellsWithSamePrice_MatchesEarlierSellFirst()
    {
        // Arrange
        var buy = Bid(price: 120m, volume: 100m);
        var laterSell = Bid(price: 100m, volume: 100m, createdAt: CreatedAt.AddMinutes(1));
        var earlierSell = Bid(price: 100m, volume: 100m, createdAt: CreatedAt);

        // Act
        var result = ClearingCalculator.Calculate([buy], [laterSell, earlierSell]);

        // Assert
        AssertAccepted(result, new(buy.BidId, 100m), new(earlierSell.BidId, 100m));
    }

    [Fact] // C2
    public void Calculate_BuysWithSamePrice_MatchesEarlierBuyFirst()
    {
        // Arrange
        var laterBuy = Bid(price: 120m, volume: 100m, createdAt: CreatedAt.AddMinutes(1));
        var earlierBuy = Bid(price: 120m, volume: 100m, createdAt: CreatedAt);
        var sell = Bid(price: 100m, volume: 100m);

        // Act
        var result = ClearingCalculator.Calculate([laterBuy, earlierBuy], [sell]);

        // Assert
        AssertAccepted(result, new(earlierBuy.BidId, 100m), new(sell.BidId, 100m));
    }

    [Fact] // C2
    public void Calculate_SellsWithSamePriceAndTime_MatchesLowerBidIdFirst()
    {
        // Arrange
        var buy = Bid(price: 120m, volume: 100m);
        var higherIdSell = Bid(price: 100m, volume: 100m, id: Guid.Parse("00000000-0000-0000-0000-000000000002"));
        var lowerIdSell = Bid(price: 100m, volume: 100m, id: Guid.Parse("00000000-0000-0000-0000-000000000001"));

        // Act
        var result = ClearingCalculator.Calculate([buy], [higherIdSell, lowerIdSell]);

        // Assert
        AssertAccepted(result, new(buy.BidId, 100m), new(lowerIdSell.BidId, 100m));
    }

    private static void AssertNoTrade(ClearingResult result)
    {
        Assert.Null(result.Price);
        Assert.Equal(0m, result.Volume);
        Assert.Empty(result.Accepted);
    }

    // Order of accepted bids is not part of the contract, so compare without it.
    private static void AssertAccepted(ClearingResult result, params AcceptedBid[] expected)
    {
        Assert.Equal(expected.Length, result.Accepted.Count);
        foreach (var bid in expected)
            Assert.Contains(bid, result.Accepted);
    }

    private static ClearingBid Bid(decimal price = 50m, decimal volume = 100m, DateTime? createdAt = null, Guid? id = null)
        => new(id ?? Guid.NewGuid(), volume, price, createdAt ?? CreatedAt);
}
