using SlackWater.Api;
using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Infrastructure;

const string connectionStringName = "SlackWater";

var builder = WebApplication.CreateBuilder(args);
builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration.GetConnectionString(connectionStringName))
    .AddHttpApi();

var app = builder.Build();
app.UseExceptionHandler(ProblemAnswers.ForExceptions);
app.UseStatusCodePages();
app.MapControllers();

await app.Services.MigrateDatabaseAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();
