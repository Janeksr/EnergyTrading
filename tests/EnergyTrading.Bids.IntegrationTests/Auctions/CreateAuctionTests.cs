using System.Net;
using System.Net.Http.Json;
using EnergyTrading.Bids.Endpoints.Auctions;
using EnergyTrading.Bids.IntegrationTests.Infrastructure;

namespace EnergyTrading.Bids.IntegrationTests.Auctions;

public class CreateAuctionTests(BidsApiFactory factory) : IClassFixture<BidsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Post_FullHourInFuture_Returns201()
    {
        var deliveryStart = new DateTime(2030, 1, 15, 18, 0, 0, DateTimeKind.Utc);

        var response = await _client.PostAsJsonAsync(AuctionEndpoints.Endpoint, new { deliveryStart });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
    
    [Fact]
    public async Task Post_NotFullHour_Returns400()
    {
        var deliveryStart = new DateTime(2030, 1, 15, 18, 5, 0, DateTimeKind.Utc);

        var response = await _client.PostAsJsonAsync(AuctionEndpoints.Endpoint, new { deliveryStart });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
    
    [Fact]
    public async Task Post_DuplicationForTheSameHour_Returns409()
    {
        var deliveryStart = new DateTime(2030, 1, 15, 19, 0, 0, DateTimeKind.Utc);
        var firstResponse = await _client.PostAsJsonAsync(AuctionEndpoints.Endpoint, new { deliveryStart });
        var secondResponse = await _client.PostAsJsonAsync(AuctionEndpoints.Endpoint, new { deliveryStart });

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }

    [Fact]
    public async Task Post_NotUtc_Returns400()
    {
        const string deliveryStart = "2030-01-15T20:00:00";

        var response = await _client.PostAsJsonAsync(AuctionEndpoints.Endpoint, new { deliveryStart });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_InThePast_Returns400()
    {
        var deliveryStart = new DateTime(2020, 1, 15, 18, 0, 0, DateTimeKind.Utc);

        var response = await _client.PostAsJsonAsync(AuctionEndpoints.Endpoint, new { deliveryStart });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}