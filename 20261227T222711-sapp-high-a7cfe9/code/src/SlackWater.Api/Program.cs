using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics;
using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddApplication().AddInfrastructure();
builder.Services
    .AddControllers(options => options.ModelBinderProviders.Insert(0, new MomentModelBinderProvider()))
    .AddJsonOptions(options =>
    {
        var json = options.JsonSerializerOptions;
        json.RespectNullableAnnotations = true;
        json.RespectRequiredConstructorParameters = true;
        json.NumberHandling = JsonNumberHandling.Strict;
        json.Converters.Add(new JsonStringEnumConverter());
        json.Converters.Add(new MomentJsonConverter());
    });

var app = builder.Build();
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    ExceptionHandler = Problems.WriteAsync,
    StatusCodeSelector = exception =>
        exception is BadHttpRequestException bad ? bad.StatusCode : StatusCodes.Status500InternalServerError,
});
app.UseStatusCodePages(context => Problems.WriteAsync(context.HttpContext));
app.MapControllers();

await app.Services.MigrateDatabaseAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();
