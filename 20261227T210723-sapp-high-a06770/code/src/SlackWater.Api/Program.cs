using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddApiControllers();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddApplication();
builder.Services.AddInfrastructure();

var app = builder.Build();
app.UseProblemDocuments();
app.MapControllers();
await app.Services.PrepareDatabaseAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();
