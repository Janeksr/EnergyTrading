using EnergyTrading.Bids.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyTrading.Bids.Data.Configurations;

public class BidConfiguration : IEntityTypeConfiguration<Bid>
{
    public void Configure(EntityTypeBuilder<Bid> builder)
    {
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).ValueGeneratedNever();

        builder.Property(b => b.Side).HasConversion<string>().HasMaxLength(4);
        builder.Property(b => b.Participant).HasMaxLength(200).UseCollation("Polish_100_CI_AS");
        builder.Property(b => b.Volume).HasPrecision(18, 3);
        builder.Property(b => b.Price).HasPrecision(18, 2);

        builder.HasIndex(b => new { b.AuctionId, b.Participant }).IsUnique();
    }
}
