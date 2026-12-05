using System.Net;
using System.Net.Http.Json;
using EnergyTrading.Bids.IntegrationTests.Infrastructure;

namespace EnergyTrading.Bids.IntegrationTests.Auctions;

public class CreateAuctionTests(BidsApiFactory factory) : IClassFixture<BidsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Post_FullHourInFuture_Returns201()
    {
        var deliveryStart = new DateTime(2030, 1, 15, 18, 0, 0, DateTimeKind.Utc);

        var response = await _client.PostAsJsonAsync("/auctions", new { deliveryStart });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}