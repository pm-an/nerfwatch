using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Application.Common;
using SlackWater.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication().AddInfrastructure();
builder.Services.AddSingleton<IProblemDetailsWriter, AnyClientProblemWriter>();
builder.Services.AddProblemDetails();
builder.Services
    .AddControllers(options => options.ModelBinderProviders.Insert(0, new UtcTimeBinderProvider()))
    .AddJsonOptions(options =>
    {
        // The converter errors name internal types, so the client gets a general message instead.
        options.AllowInputFormatterExceptionMessages = false;
        ApiJson.Configure(options.JsonSerializerOptions);
        // Only here: the OpenAPI document cannot see the format of a type with its own converter.
        options.JsonSerializerOptions.Converters.Add(new UtcTimeConverter());
    });
builder.Services.ConfigureHttpJsonOptions(options => ApiJson.Configure(options.SerializerOptions));
builder.Services.AddHarbourOpenApi();

var app = builder.Build();

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = exception => exception is BadHttpRequestException badRequest
        ? badRequest.StatusCode
        : StatusCodes.Status500InternalServerError,
});
app.UseStatusCodePages();
app.MapControllers();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

await app.Services.PrepareDatabaseAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();
