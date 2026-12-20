namespace EnergyTrading.Bids.Domain.Errors;

public static class AuctionErrors
{
    public const string NotFullHour = "auction.not_full_hour";
    public const string NotUtc = "auction.not_utc";
    public const string NotInFuture = "auction.not_in_future";
    public const string NotOpen = "auction.not_open";
    public const string NotClosed = "auction.not_closed";
    public const string DeliveryStarted = "auction.delivery_started";
}
