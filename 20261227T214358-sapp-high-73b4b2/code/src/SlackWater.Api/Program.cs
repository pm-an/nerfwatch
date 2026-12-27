using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("SlackWater")
    ?? throw new InvalidOperationException("The connection string 'SlackWater' is not configured.");

builder.Services.AddApplication().AddInfrastructure(connectionString);
builder.Services.AddControllers().AddJsonOptions(options => ApiJson.Configure(options.JsonSerializerOptions));
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseProblemResponses();
app.MapControllers();

await app.Services.PrepareDatabaseAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();
