using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnergyTrading.Bids.Endpoints.Auctions;
using EnergyTrading.Bids.IntegrationTests.Infrastructure;

namespace EnergyTrading.Bids.IntegrationTests.Auctions;

public class CloseAuctionTests(BidsApiFactory factory) : IClassFixture<BidsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();
    private readonly DateTime _now = factory.Time.GetUtcNow().UtcDateTime;

    [Fact]
    public async Task Post_OpenAuction_Returns200AndClosedStatus()
    {
        // Arrange
        var auctionId = await CreateValidAuction(1);

        // Act
        var response = await _client.PostAsync(CloseUrl(auctionId), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Closed", body.GetProperty("status").GetString());
    }

    private async Task<Guid> CreateValidAuction(int hour)
    {
        var deliveryStart = _now.AddDays(1).AddHours(hour);
        var jsonResponse = await _client.PostAsJsonAsync(AuctionEndpoints.AuctionEndpoint, new { deliveryStart });
        jsonResponse.EnsureSuccessStatusCode();

        var response = await jsonResponse.Content.ReadFromJsonAsync<CreateAuctionResponse>();
        return response!.Id;
    }

    private static string CloseUrl(Guid id) => $"{AuctionEndpoints.AuctionEndpoint}/{id}/close";
}
