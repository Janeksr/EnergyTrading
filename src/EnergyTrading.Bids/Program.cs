using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var connectionString = new SqlConnectionStringBuilder(builder.Configuration.GetConnectionString("Bids") ?? throw new InvalidOperationException("Missing connection string 'Bids'."))
{
    Password = builder.Configuration["Database:Password"] ?? throw new InvalidOperationException("Missing 'Database:Password'.")
}.ConnectionString;


var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.Run();
