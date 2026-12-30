using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Infrastructure;
using SlackWater.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("SlackWater")
    ?? throw new InvalidOperationException("Set ConnectionStrings__SlackWater.");

builder.Services
    .AddApplication()
    .AddInfrastructure(connectionString)
    .AddHttp();

var app = builder.Build();
app.UseProblemResponses();
app.MapControllers();
await app.Services.InitializeDatabaseAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();
