using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services
    .AddSingleton(TimeProvider.System)
    .AddApplication()
    .AddInfrastructure(builder.Configuration.GetConnectionString("SlackWater"))
    .AddStrictJson()
    .AddProblemDetails()
    .AddControllers();

var app = builder.Build();
app.UseProblemAnswers();
app.MapControllers();
await app.Services.PrepareDatabaseAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();
