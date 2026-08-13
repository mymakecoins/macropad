using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using MacroPad.Api.Authentication;
using MacroPad.Api.Endpoints;
using MacroPad.Api;
using MacroPad.Application.Abstractions;
using MacroPad.Application.Access;
using MacroPad.Application.Configuration;
using MacroPad.Application.Execution;
using MacroPad.Infrastructure.Persistence;
using MacroPad.Infrastructure.Security;
using MacroPad.Infrastructure.Execution;
using MacroPad.Infrastructure.Recovery;

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow);
builder.Services.AddAuthorization(options =>
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddAuthentication("Bearer")
    .AddScheme<AuthenticationSchemeOptions, DevelopmentBearerAuthenticationHandler>("Bearer", _ => { });
builder.Services.AddDbContext<MacroPadDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("MacroPad") ?? "Data Source=macropad.db"));
builder.Services.AddScoped<IConfigurationRepository, ConfigurationRepository>();
builder.Services.AddScoped<ExecutionRepository>();
builder.Services.AddScoped<IMacroRepository>(sp => sp.GetRequiredService<ExecutionRepository>());
builder.Services.AddScoped<IExecutionRepository>(sp => sp.GetRequiredService<ExecutionRepository>());
builder.Services.AddSingleton<IClock, MacroPad.Application.Execution.SystemClock>();
builder.Services.AddSingleton<BoundedSerialExecutionQueue>();
builder.Services.AddSingleton<IExecutionQueue>(sp => sp.GetRequiredService<BoundedSerialExecutionQueue>());
builder.Services.AddSingleton<IExecutionSink, FakeExecutionSink>();
builder.Services.AddSingleton<IInputExecutor, FakeInputExecutor>();
builder.Services.AddScoped<ExecutionRecoveryService>();
builder.Services.AddScoped<ExecutionRetentionService>();
builder.Services.AddScoped<RequestExecutionHandler>();
builder.Services.AddScoped<ExecutionWorker>();
builder.Services.AddHostedService<ExecutionHostedService>();
builder.Services.AddScoped<IDeviceTokenStore, DeviceTokenStore>();
builder.Services.AddSingleton<TokenHasher>();
builder.Services.AddSingleton<DevelopmentDeviceSeeder>();
builder.Services.AddScoped<CreateConfigurationHandler>();
builder.Services.AddScoped<ListConfigurationsHandler>();
builder.Services.AddScoped<UpdateConfigurationHandler>();
builder.Services.AddScoped<DeleteConfigurationHandler>();
builder.Services.AddScoped<DeviceAuthentication>();
var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MacroPadDbContext>();
    await db.Database.MigrateAsync();
    await db.ApplyOperationalPragmasAsync();
    await scope.ServiceProvider.GetRequiredService<ExecutionRecoveryService>()
        .RecoverAsync(CancellationToken.None);
    await scope.ServiceProvider.GetRequiredService<ExecutionRetentionService>()
        .PruneAsync(CancellationToken.None);
    var seed = await scope.ServiceProvider.GetRequiredService<DevelopmentDeviceSeeder>()
        .SeedAsync(db, app.Environment.EnvironmentName, CancellationToken.None,
            app.Configuration["Development:Token"]);
    if (seed?.RawToken is not null)
        app.Logger.LogInformation("Development device initialized with device id {DeviceId}; bearer token is available through local development configuration", seed.DeviceId);
}

app.UseAuthentication();
app.UseAuthorization();
app.MapHealthEndpoints();
app.MapConfigurationEndpoints();
app.MapExecutionEndpoints();
app.MapGet("/", () => Results.Ok(new { service = "macropad" })).RequireAuthorization();
app.MapGet("/openapi/v1.json", () => Results.Json(new
{
    openapi = "3.0.3",
    info = new { title = "MacroPad API", version = "v1" },
    paths = new { health = new { get = new { summary = "Health check" } }, configurations = new { get = new { } } }
})).RequireAuthorization();

app.Run();

public partial class Program { }
