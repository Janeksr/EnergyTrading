namespace EnergyTrading.Bids.Domain.Errors;

public static class BidErrors
{
    public const string InvalidSide = "bid.invalid_side";
    public const string ParticipantEmpty = "bid.participant_empty";
    public const string ParticipantTooLong = "bid.participant_too_long";
    public const string VolumeOutOfRange = "bid.volume_out_of_range";
    public const string VolumeTooPrecise = "bid.volume_too_precise";
    public const string PriceNotPositive = "bid.price_not_positive";
    public const string PriceTooHigh = "bid.price_too_high";
    public const string PriceTooPrecise = "bid.price_too_precise";
}
