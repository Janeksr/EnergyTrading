using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using EnergyTrading.Bids.Endpoints.Auctions;
using EnergyTrading.Bids.IntegrationTests.Infrastructure;

namespace EnergyTrading.Bids.IntegrationTests.Auctions;

public class CreateAuctionTests(BidsApiFactory factory) : IClassFixture<BidsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();
    private readonly DateTime _now = factory.Time.GetUtcNow().UtcDateTime;

    [Fact]
    public async Task Post_FullHourInFuture_Returns201()
    {
        // Arrange
        var deliveryStart = _now.AddDays(1).AddHours(18);

        // Act
        var response = await _client.PostAsJsonAsync(AuctionEndpoints.AuctionEndpoint, new { deliveryStart });

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Post_NotFullHour_Returns400()
    {
        // Arrange
        var deliveryStart = _now.AddDays(1).AddHours(18).AddMinutes(5);

        // Act
        var response = await _client.PostAsJsonAsync(AuctionEndpoints.AuctionEndpoint, new { deliveryStart });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_DuplicationForTheSameHour_Returns409()
    {
        // Arrange
        var deliveryStart = _now.AddDays(1).AddHours(19);
        var firstResponse = await _client.PostAsJsonAsync(AuctionEndpoints.AuctionEndpoint, new { deliveryStart });

        // Act
        var secondResponse = await _client.PostAsJsonAsync(AuctionEndpoints.AuctionEndpoint, new { deliveryStart });

        // Assert
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }

    [Fact]
    public async Task Post_NotUtc_Returns400()
    {
        // Arrange
        var deliveryStart = _now.AddDays(1).AddHours(20).ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);

        // Act
        var response = await _client.PostAsJsonAsync(AuctionEndpoints.AuctionEndpoint, new { deliveryStart });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_InThePast_Returns400()
    {
        // Arrange
        var deliveryStart = _now.AddDays(-1).AddHours(18);

        // Act
        var response = await _client.PostAsJsonAsync(AuctionEndpoints.AuctionEndpoint, new { deliveryStart });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
