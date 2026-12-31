using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Infrastructure;

const string ConnectionStringName = "SlackWater";

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers(options => options.ModelBinderProviders.Insert(0, new TimeModelBinderProvider()))
    .AddJsonOptions(options =>
    {
        options.AllowInputFormatterExceptionMessages = false;
        options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict;
        options.JsonSerializerOptions.Converters.Add(new UtcDateTimeOffsetConverter());
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
    });
builder.Services.AddProblemDetails();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(provider =>
    provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionStringName)
    ?? throw new InvalidOperationException($"The connection string {ConnectionStringName} is not set."));
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

var app = builder.Build();

app.UseProblemDocuments();
app.MapControllers();
app.MapHealthChecks(Routes.Health, new HealthCheckOptions
{
    ResponseWriter = (context, report) => report.Status == HealthStatus.Healthy
        ? Task.CompletedTask
        : Results.Problem(statusCode: context.Response.StatusCode).ExecuteAsync(context),
});

await app.Services.MigrateDatabaseAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();
