using System.Collections.Concurrent;
using EnergyTrading.Contracts;
using MassTransit;

namespace EnergyTrading.Bids.IntegrationTests.Infrastructure;

// Tells a test when the service is done with an AuctionCleared message, and with what outcome.
public class AuctionClearedObserver : IConsumeObserver
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private readonly ConcurrentDictionary<Guid, TaskCompletionSource<Exception?>> _outcomes = new();

    /// <summary>Returns the exception thrown by the consumer, or null when the message was consumed.</summary>
    public async Task<Exception?> WaitForAsync(Guid messageId)
    {
        try
        {
            return await Outcome(messageId).Task.WaitAsync(Timeout);
        }
        catch (TimeoutException)
        {
            throw new TimeoutException("AuctionCleared was not consumed.");
        }
    }

    public Task PreConsume<T>(ConsumeContext<T> context) where T : class => Task.CompletedTask;

    public Task PostConsume<T>(ConsumeContext<T> context) where T : class => Finish(context, null);

    public Task ConsumeFault<T>(ConsumeContext<T> context, Exception exception) where T : class => Finish(context, exception);

    private Task Finish<T>(ConsumeContext<T> context, Exception? exception) where T : class
    {
        if (context.Message is AuctionCleared)
            Outcome(context.MessageId!.Value).TrySetResult(exception);

        return Task.CompletedTask;
    }

    private TaskCompletionSource<Exception?> Outcome(Guid messageId) =>
        _outcomes.GetOrAdd(messageId, _ => new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously));
}
