using EnergyTrading.Bids.Data;
using EnergyTrading.Bids.Endpoints.Auctions;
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

builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapAuctionEndpoints();

app.Run();
