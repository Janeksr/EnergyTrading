using EnergyTrading.Bids.Data;
using EnergyTrading.Contracts;
using MassTransit;
using MassTransit.DependencyInjection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Testcontainers.MsSql;

namespace EnergyTrading.Bids.IntegrationTests.Infrastructure;

public class BidsApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _db = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
    private readonly AuctionClearedObserver _auctionCleared = new();

    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

    public AuctionClosedRecorder AuctionClosed { get; } = new();

    public CloseCommitFailure CommitFailure { get; } = new();

    public async Task InitializeAsync()
    {
        await _db.StartAsync();

        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<BidsDbContext>();
        await context.Database.MigrateAsync();
    }

    /// <summary>
    /// Publishes the message the way the Clearing service does and waits until the Bids service is done with it.
    /// Returns the exception thrown by the consumer, or null when the message was consumed.
    /// </summary>
    public async Task<Exception?> ConsumeAsync(AuctionCleared message)
    {
        var messageId = Guid.NewGuid();
        await Services.GetRequiredService<IBus>().Publish(message, x => x.MessageId = messageId);

        return await _auctionCleared.WaitForAsync(messageId);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var connection = new SqlConnectionStringBuilder(_db.GetConnectionString())
        {
            InitialCatalog = "EnergyTradingBids_Tests"
        };

        builder.UseSetting("ConnectionStrings:Bids", connection.ConnectionString);
        builder.UseSetting("Database:Password", connection.Password);

        builder.ConfigureTestServices(services =>
        {
            // The harness swaps RabbitMQ for an in-memory transport, but it also drops the registration that sends
            // Publish through the outbox. The one from Program.cs is put back, so the tests use the real outbox.
            var outbox = services.Single(x => x.ServiceType == typeof(IScopedBusContextProvider<IBus>));
            services.AddMassTransitTestHarness(x => x.AddConsumer<AuctionClosedRecordingConsumer>());
            services.Replace(outbox);

            services.AddSingleton(AuctionClosed);
            services.AddConsumeObserver(_ => _auctionCleared);
            services.ConfigureDbContext<BidsDbContext>(o => o.AddInterceptors(CommitFailure));
            services.AddSingleton<TimeProvider>(Time);
        });
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _db.DisposeAsync();
    }
}