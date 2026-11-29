using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EnergyTrading.Bids.Data;

// datetime2 does not store DateTime.Kind, so it is restored when reading.
public class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value,
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
