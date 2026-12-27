using SlackWater.Api;
using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("SlackWater")
    ?? throw new InvalidOperationException(ApiTexts.ConnectionMissing);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);
builder.Services.AddSingleton<IProblemDetailsWriter, JsonProblemWriter>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<BadRequestExceptionHandler>();
builder.Services
    .AddControllers(options => options.ModelBinderProviders.Insert(0, new IsoTimeModelBinderProvider()))
    .AddJsonOptions(options => JsonFormat.Apply(options.JsonSerializerOptions));

// The generator of the API description reads these options instead of the ones of the controllers.
builder.Services.ConfigureHttpJsonOptions(options => JsonFormat.Apply(options.SerializerOptions));
builder.Services.AddOpenApi(options => options.DescribeSlackWater());

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapOpenApi();
app.MapControllers();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<HarbourDatabase>().PrepareAsync(app.Lifetime.ApplicationStopping);
}

await app.RunAsync();
