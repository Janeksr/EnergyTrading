using EnergyTrading.Bids.Data;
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