using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Infrastructure;

const string ConnectionName = "SlackWater";

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString(ConnectionName)
    ?? throw new InvalidOperationException($"The connection string {ConnectionName} is missing.");

builder.Services.AddApplication().AddInfrastructure(connectionString);
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(options => options.AddSchemaTransformer(ApiJson.DescribeTimesAsync));

// Controllers and the OpenAPI document read different options, so both get the same settings.
builder.Services.AddControllers().AddJsonOptions(options => ApiJson.Configure(options.JsonSerializerOptions));
builder.Services.ConfigureHttpJsonOptions(options => ApiJson.Configure(options.SerializerOptions));

var app = builder.Build();
app.UseProblemDocuments();
app.MapOpenApi();
app.MapControllers();
await app.Services.MigrateDatabaseAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();
