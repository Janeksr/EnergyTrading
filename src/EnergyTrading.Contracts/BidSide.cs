using System.Text.Json.Serialization;

namespace EnergyTrading.Contracts;

// Sent as "Buy" or "Sell", not as a number.
[JsonConverter(typeof(JsonStringEnumConverter<BidSide>))]
public enum BidSide
{
    Buy,
    Sell
}
