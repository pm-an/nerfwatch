using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddApplication().AddInfrastructure().AddHttp();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapControllers();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

await app.Services.PrepareDatabaseAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();
