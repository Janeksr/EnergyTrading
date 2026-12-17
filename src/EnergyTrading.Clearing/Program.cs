using EnergyTrading.Clearing;
using MassTransit;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<Worker>();

#region RabbitMQ

builder.Services.AddMassTransit(x =>
{
    // x.AddConsumer<AuctionClosedConsumer>();

    x.UsingRabbitMq((context, cfg) =>
    {
        var rabbit = builder.Configuration.GetSection("RabbitMq");
        cfg.Host(rabbit["Host"], "/", h =>
        {
            h.Username(rabbit["Username"]  ?? throw new InvalidOperationException("Missing 'RabbitMq:Username'."));
            h.Password(rabbit["Password"]  ?? throw new InvalidOperationException("Missing 'RabbitMq:Password'."));
        });

        cfg.ConfigureEndpoints(context);
    });
});

#endregion

var host = builder.Build();
host.Run();