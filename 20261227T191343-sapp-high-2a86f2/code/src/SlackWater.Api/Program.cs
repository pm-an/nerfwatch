using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Infrastructure;

const string ConnectionName = "SlackWater";

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString(ConnectionName)
    ?? throw new InvalidOperationException($"The connection string {ConnectionName} is missing.");

builder.Services
    .AddSingleton(TimeProvider.System)
    .AddApplication()
    .AddInfrastructure(connectionString)
    .AddProblemDetails()
    .AddOpenApi(options => options.FollowContract())
    .AddControllers(options => options.ModelBinderProviders.Insert(0, new UtcTimeBinderProvider()))
    .AddJsonOptions(options => ConfigureJson(options.JsonSerializerOptions));
builder.Services.ConfigureHttpJsonOptions(options => ConfigureJson(options.SerializerOptions));

var app = builder.Build();
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = exception => exception is BadHttpRequestException refused ? refused.StatusCode : StatusCodes.Status500InternalServerError,
    ExceptionHandler = context => Problems.WriteAsync(context),
});
app.UseStatusCodePages(context => Problems.WriteAsync(context.HttpContext));
app.MapOpenApi();
app.MapControllers();

await app.Services.MigrateHarbourAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();

static void ConfigureJson(JsonSerializerOptions options)
{
    options.NumberHandling = JsonNumberHandling.Strict;
    options.RespectNullableAnnotations = true;
    options.RespectRequiredConstructorParameters = true;
    options.Converters.Add(new JsonStringEnumConverter());
    options.Converters.Add(new UtcTimeConverter());
}
