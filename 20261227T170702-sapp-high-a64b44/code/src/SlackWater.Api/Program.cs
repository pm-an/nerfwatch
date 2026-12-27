using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Infrastructure;

const string connectionName = "SlackWater";

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString(connectionName)
    ?? throw new InvalidOperationException($"The connection string {connectionName} is missing.");
builder.Services.AddApplication().AddInfrastructure(connectionString).AddHttpApi();

var app = builder.Build();
await app.Services.PrepareDatabaseAsync(app.Lifetime.ApplicationStopping);
app.UseProblemDocuments();
app.MapControllers();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

await app.RunAsync();
