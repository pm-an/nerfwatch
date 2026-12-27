using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration.GetConnectionString("SlackWater")
        ?? throw new InvalidOperationException(ErrorTexts.NoConnectionString))
    .AddSingleton<IProblemDetailsWriter, ProblemWriter>()
    .AddProblemDetails()
    .AddOpenApi(options => options.AddSchemaTransformer<TimeSchema>())
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.UseContract());
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.UseContract());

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

await app.Services.MigrateDatabaseAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();
