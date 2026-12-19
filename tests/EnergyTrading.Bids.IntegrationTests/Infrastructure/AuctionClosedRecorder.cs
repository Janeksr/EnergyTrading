using System.Collections.Concurrent;
using EnergyTrading.Contracts;
using MassTransit;

namespace EnergyTrading.Bids.IntegrationTests.Infrastructure;

// Stands in for the Clearing service: it sees a message only after the outbox has really sent it.
public class AuctionClosedRecorder
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private readonly ConcurrentQueue<AuctionClosed> _received = new();

    public void Add(AuctionClosed message) => _received.Enqueue(message);

    public IReadOnlyList<AuctionClosed> For(Guid auctionId) =>
        _received.Where(x => x.AuctionId == auctionId).ToList();

    public async Task WaitForAsync(Guid auctionId)
    {
        using var timeout = new CancellationTokenSource(Timeout);

        while (For(auctionId).Count == 0)
        {
            if (timeout.IsCancellationRequested)
                throw new TimeoutException($"No AuctionClosed received for auction {auctionId}.");

            await Task.Delay(50);
        }
    }
}

public class AuctionClosedRecordingConsumer(AuctionClosedRecorder recorder) : IConsumer<AuctionClosed>
{
    public Task Consume(ConsumeContext<AuctionClosed> context)
    {
        recorder.Add(context.Message);
        return Task.CompletedTask;
    }
}
