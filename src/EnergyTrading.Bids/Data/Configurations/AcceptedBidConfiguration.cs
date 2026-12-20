using EnergyTrading.Bids.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyTrading.Bids.Data.Configurations;

public class AcceptedBidConfiguration : IEntityTypeConfiguration<AcceptedBid>
{
    public void Configure(EntityTypeBuilder<AcceptedBid> builder)
    {
        builder.HasKey(a => a.BidId);
        builder.Property(a => a.BidId).ValueGeneratedNever();

        builder.Property(a => a.AcceptedVolume).HasPrecision(18, 3);

        // SQL Server allows only one cascade path from Auctions to AcceptedBids, and it goes through Results.
        // Restrict on this side also means that a bid which is part of a result cannot be deleted on its own.
        builder.HasOne<Bid>().WithOne().HasForeignKey<AcceptedBid>(a => a.BidId).OnDelete(DeleteBehavior.Restrict);
    }
}
