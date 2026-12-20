using EnergyTrading.Bids.Domain.Entities;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace EnergyTrading.Bids.Data;

public class BidsDbContext(DbContextOptions<BidsDbContext> options) : DbContext(options)
{
    public DbSet<Auction> Auctions => Set<Auction>();
    public DbSet<Bid> Bids => Set<Bid>();
    public DbSet<AuctionResult> Results => Set<AuctionResult>();
    public DbSet<AcceptedBid> AcceptedBids => Set<AcceptedBid>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BidsDbContext).Assembly);

        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
    }
}
