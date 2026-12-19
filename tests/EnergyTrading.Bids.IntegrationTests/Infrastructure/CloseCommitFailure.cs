using System.Data.Common;
using EnergyTrading.Bids.Domain.Entities;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EnergyTrading.Bids.IntegrationTests.Infrastructure;

// Fails the next commit that involves an auction, after everything has been saved in the transaction.
// Commits of the outbox delivery service track no auctions, so they are left alone.
public class CloseCommitFailure : DbTransactionInterceptor
{
    private int _armed;

    public void FailNextCommit() => Interlocked.Exchange(ref _armed, 1);

    public override ValueTask<InterceptionResult> TransactionCommittingAsync(
        DbTransaction transaction, TransactionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
    {
        var isAuctionCommit = eventData.Context!.ChangeTracker.Entries<Auction>().Any();

        if (isAuctionCommit && Interlocked.Exchange(ref _armed, 0) == 1)
            throw new InvalidOperationException("Commit failed on purpose.");

        return ValueTask.FromResult(result);
    }
}
