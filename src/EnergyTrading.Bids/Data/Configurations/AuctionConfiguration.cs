using EnergyTrading.Bids.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyTrading.Bids.Data.Configurations;

public class AuctionConfiguration : IEntityTypeConfiguration<Auction>
{
    public void Configure(EntityTypeBuilder<Auction> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.RowVersion).IsRowVersion();

        builder.HasIndex(a => a.DeliveryStart).IsUnique();

        builder.HasMany(a => a.Bids).WithOne().HasForeignKey(b => b.AuctionId);
        builder.HasOne(a => a.Result).WithOne().HasForeignKey<AuctionResult>(r => r.AuctionId);
    }
}
