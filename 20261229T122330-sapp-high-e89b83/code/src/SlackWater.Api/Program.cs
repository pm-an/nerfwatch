using SlackWater.Api;
using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("SlackWater")
    ?? throw new InvalidOperationException("ConnectionStrings__SlackWater is not set.");

builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);
builder.Services.AddHarbourApi();

var app = builder.Build();
app.UseProblemDocuments();
app.MapControllers();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

await app.Services.MigrateDatabaseAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();
