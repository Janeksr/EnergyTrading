using EnergyTrading.Bids.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyTrading.Bids.Data.Configurations;

public class AuctionResultConfiguration : IEntityTypeConfiguration<AuctionResult>
{
    public void Configure(EntityTypeBuilder<AuctionResult> builder)
    {
        builder.HasKey(r => r.AuctionId);
        builder.Property(r => r.AuctionId).ValueGeneratedNever();

        builder.Property(r => r.ClearingPrice).HasPrecision(18, 2);
        builder.Property(r => r.Volume).HasPrecision(18, 3);

        builder.HasMany(r => r.AcceptedBids).WithOne().HasForeignKey(a => a.AuctionId);
    }
}
