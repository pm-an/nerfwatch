using System.Text.Json.Serialization;
using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Infrastructure;

const string BoardOriginKey = "Cors:BoardOrigin";

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddApplication().AddInfrastructure().AddCors();
builder.Services.AddSingleton<IProblemDetailsWriter, ProblemWriter>();
builder.Services.AddProblemDetails();
builder.Services.AddControllers().AddJsonOptions(options =>
{
    var json = options.JsonSerializerOptions;
    json.Converters.Add(new TimestampConverter());
    json.Converters.Add(new JsonStringEnumConverter());
    json.NumberHandling = JsonNumberHandling.Strict;
    json.RespectNullableAnnotations = true;
    json.RespectRequiredConstructorParameters = true;
});

var app = builder.Build();
await app.Services.MigrateDatabaseAsync(app.Lifetime.ApplicationStopping);

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = exception => exception is BadHttpRequestException bad
        ? bad.StatusCode
        : StatusCodes.Status500InternalServerError,
});
app.UseStatusCodePages();

// The deployed board is served from another origin than the API.
if (app.Configuration[BoardOriginKey] is { Length: > 0 } origin)
{
    app.UseCors(policy => policy.WithOrigins(origin).AllowAnyHeader().AllowAnyMethod());
}

app.MapControllers();
await app.RunAsync();
