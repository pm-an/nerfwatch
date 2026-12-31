using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddApplication().AddInfrastructure(builder.Configuration);
builder.Services
    .AddControllers(options => options.ModelBinderProviders.Insert(0, new UtcTimeModelBinder()))
    .AddJsonOptions(options => JsonContract.Configure(options.JsonSerializerOptions));

// Controllers do not read these options, but the OpenAPI document does.
builder.Services.ConfigureHttpJsonOptions(options => JsonContract.Configure(options.SerializerOptions));
builder.Services.AddOpenApi(options => options.AddSchemaTransformer<TimeSchemaTransformer>());

var app = builder.Build();
app.UseProblemDocuments();
app.MapControllers();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

await app.Services.MigrateHarbourAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();
