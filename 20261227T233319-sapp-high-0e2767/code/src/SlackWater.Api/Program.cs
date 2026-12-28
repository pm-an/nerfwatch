using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Infrastructure;

const string connectionName = "SlackWater";

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString(connectionName)
    ?? throw new InvalidOperationException($"The connection string {connectionName} is missing.");

builder.Services.AddApplication().AddInfrastructure(connectionString);
builder.Services.AddSingleton<IProblemDetailsWriter, ProblemWriter>().AddProblemDetails();
builder.Services.AddControllers().AddJsonOptions(options =>
{
    JsonContract.Apply(options.JsonSerializerOptions);
    options.JsonSerializerOptions.Converters.Add(new UtcTimeConverter());
});
builder.Services.ConfigureHttpJsonOptions(options => JsonContract.Apply(options.SerializerOptions));
builder.Services.AddOpenApi();

var app = builder.Build();
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = exception => exception is BadHttpRequestException badRequest
        ? badRequest.StatusCode
        : StatusCodes.Status500InternalServerError,
});
app.UseStatusCodePages();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<DatabaseSetup>().RunAsync(app.Lifetime.ApplicationStopping);
}

await app.RunAsync();
