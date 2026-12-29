using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("SlackWater")
    ?? throw new InvalidOperationException("The connection string SlackWater is not set.");

builder.Services.AddInfrastructure(connectionString).AddApplication();
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new UtcDateTimeConverter());
    options.AllowInputFormatterExceptionMessages = false;
});
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<BadRequestExceptionHandler>();
builder.Services.AddCors();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages(context =>
    Results.Problem(statusCode: context.HttpContext.Response.StatusCode).ExecuteAsync(context.HttpContext));
if (app.Configuration["BoardOrigin"] is { } boardOrigin)
{
    app.UseCors(policy => policy.WithOrigins(boardOrigin).AllowAnyHeader().AllowAnyMethod());
}

app.MapControllers();
await app.Services.InitializeDatabaseAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();

public partial class Program;
