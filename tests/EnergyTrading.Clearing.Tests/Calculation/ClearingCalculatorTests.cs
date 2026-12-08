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

    private static void AssertNoTrade(ClearingResult result)
    {
        Assert.Null(result.Price);
        Assert.Equal(0m, result.Volume);
        Assert.Empty(result.Accepted);
    }

    private static ClearingBid Bid(decimal price = 50m, decimal volume = 100m, DateTime? createdAt = null) => new(Guid.NewGuid(), volume, price, createdAt ?? CreatedAt);
}