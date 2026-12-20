using EnergyTrading.Clearing.Consumers;
using MassTransit;

var builder = Host.CreateApplicationBuilder(args);

#region RabbitMQ

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<AuctionClosedConsumer>().Endpoint(e => e.Name = "clearing");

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

var host = builder.Build();
host.Run();