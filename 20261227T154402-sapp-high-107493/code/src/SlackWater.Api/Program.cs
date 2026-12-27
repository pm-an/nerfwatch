using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics;
using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration.GetConnectionString("SlackWater"))
    .AddSingleton<IProblemDetailsWriter, JsonProblemWriter>()
    .AddProblemDetails()
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.RespectRequiredConstructorParameters = true;
        options.JsonSerializerOptions.RespectNullableAnnotations = true;
        options.JsonSerializerOptions.Converters.Add(new UtcTimeJsonConverter());
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

var app = builder.Build();
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = exception => exception is BadHttpRequestException bad
        ? bad.StatusCode
        : StatusCodes.Status500InternalServerError,
});
app.UseStatusCodePages();
app.MapControllers();

await app.Services.InitializeDatabaseAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();
