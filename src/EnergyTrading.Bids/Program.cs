using EnergyTrading.Bids.Consumers;
using EnergyTrading.Bids.Data;
using EnergyTrading.Bids.Endpoints.Auctions;
using EnergyTrading.Bids.ErrorHandling;
using MassTransit;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

#region Db Connection

var connectionString = new SqlConnectionStringBuilder(builder.Configuration.GetConnectionString("Bids") ?? throw new InvalidOperationException("Missing connection string 'Bids'."))
{
    Password = builder.Configuration["Database:Password"] ?? throw new InvalidOperationException("Missing 'Database:Password'.")
}.ConnectionString;

builder.Services.AddDbContext<BidsDbContext>(o => o.UseSqlServer(connectionString));

#endregion

#region RabbitMQ

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<AuctionClearedConsumer>().Endpoint(e => e.Name = "bids");

    // Publish only saves the message in the OutboxMessage table, in the same transaction as the data.
    // A background service sends it to RabbitMQ after the commit.
    x.AddEntityFrameworkOutbox<BidsDbContext>(o =>
    {
        o.UseSqlServer();
        o.UseBusOutbox();
    });

    x.UsingRabbitMq((context, cfg) =>
    {
        var rabbit = builder.Configuration.GetSection("RabbitMq");
        cfg.Host(rabbit["Host"], "/", h =>
        {
            h.Username(rabbit["Username"]  ?? throw new InvalidOperationException("Missing 'RabbitMq:Username'."));
            h.Password(rabbit["Password"]  ?? throw new InvalidOperationException("Missing 'RabbitMq:Password'."));
        });
        cfg.UseMessageRetry(r => r.Interval(3, TimeSpan.FromSeconds(30)));
        cfg.ConfigureEndpoints(context);
    });
});

#endregion

#region Exception Handlers

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddExceptionHandler<UniqueConstraintExceptionHandler>();

#endregion

builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // An unreadable request body is the client's mistake; without this it would end as a 500 in Development.
    StatusCodeSelector = ex => ex is BadHttpRequestException bad ? bad.StatusCode : StatusCodes.Status500InternalServerError
});
app.UseHttpsRedirection();
app.MapAuctionEndpoints();

app.Run();
