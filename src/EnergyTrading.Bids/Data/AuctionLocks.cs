using EnergyTrading.Bids.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EnergyTrading.Bids.Data;

/// <summary>
/// Loads an auction and locks its row until the end of the transaction, so call these inside one.
/// The two locks only work as a pair: together they keep a bid from slipping in while the auction is being closed.
/// EF Core has no API for lock hints, hence the raw SQL.
/// </summary>
public static class AuctionLocks
{
    /// <summary>
    /// Shared lock: concurrent bids don't block each other, but closing the auction waits for them.
    /// </summary>
    public static Task<Auction?> FindForBiddingAsync(this DbSet<Auction> auctions, Guid id, CancellationToken ct = default) =>
        auctions
            .FromSql($"SELECT * FROM Auctions WITH (HOLDLOCK) WHERE Id = {id}")
            .SingleOrDefaultAsync(ct);

    /// <summary>
    /// Exclusive lock: waits for bids in flight and keeps new ones out.
    /// UPDLOCK is not enough, because it does not conflict with the shared lock of a bid.
    /// </summary>
    public static Task<Auction?> FindForClosingAsync(this DbSet<Auction> auctions, Guid id, CancellationToken ct = default) =>
        auctions
            .FromSql($"SELECT * FROM Auctions WITH (XLOCK, HOLDLOCK) WHERE Id = {id}")
            .SingleOrDefaultAsync(ct);
}
