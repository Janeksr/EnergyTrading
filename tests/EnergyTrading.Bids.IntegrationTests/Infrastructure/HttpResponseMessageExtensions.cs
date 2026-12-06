using System.Net.Http.Json;
using System.Text.Json;

namespace EnergyTrading.Bids.IntegrationTests.Infrastructure;

public static class HttpResponseMessageExtensions
{
    public static async Task<string?> ReadErrorCodeAsync(this HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.TryGetProperty("code", out var code) ? code.GetString() : null;
    }
}
