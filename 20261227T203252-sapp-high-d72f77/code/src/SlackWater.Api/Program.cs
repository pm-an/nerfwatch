using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("SlackWater")
    ?? throw new InvalidOperationException("ConnectionStrings__SlackWater is not set.");
builder.Services.AddApplication().AddInfrastructure(connectionString).AddApi();

var app = builder.Build();
await app.Services.MigrateDatabaseAsync(app.Lifetime.ApplicationStopping);
app.UseProblemDetailsForErrors();
app.MapControllers();
await app.RunAsync();
