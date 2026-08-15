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
using MacroPad.Infrastructure.Platform;
using MacroPad.Infrastructure.Platform.X11;
using MacroPad.Infrastructure.Platform.Wayland;
using MacroPad.Infrastructure.Desktop.ViewModels;

using MacroPad.Application.Maintenance;
using MacroPad.Application.Security;
using MacroPad.Application.Telemetry;
using MacroPad.Api.Services;
using MacroPad.Api.Middleware;

var serverStartTime = DateTimeOffset.UtcNow;
var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow);
builder.Services.AddAuthorization(options =>
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddAuthentication("Bearer")
    .AddScheme<AuthenticationSchemeOptions, DevelopmentBearerAuthenticationHandler>("Bearer", _ => { });
builder.Services.AddDbContext<MacroPadDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("MacroPad") ?? "Data Source=macropad.db"));

builder.Services.Configure<DataRetentionOptions>(builder.Configuration.GetSection("DataRetention"));
builder.Services.Configure<RateLimitingOptions>(builder.Configuration.GetSection("RateLimiting"));
builder.Services.AddSingleton(sp => new ClientIpRateLimiter(
    sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<RateLimitingOptions>>().Value,
    sp.GetRequiredService<IClock>()));

builder.Services.AddScoped<IConfigurationRepository, ConfigurationRepository>();
builder.Services.AddScoped<DeviceRepository>();
builder.Services.AddScoped<IDeviceRepository>(sp => sp.GetRequiredService<DeviceRepository>());
builder.Services.AddScoped<IDeviceTokenStore>(sp => sp.GetRequiredService<DeviceRepository>());

builder.Services.AddScoped<ExecutionRepository>();
builder.Services.AddScoped<IMacroRepository>(sp => sp.GetRequiredService<ExecutionRepository>());
builder.Services.AddScoped<IExecutionRepository>(sp => sp.GetRequiredService<ExecutionRepository>());
builder.Services.AddScoped<AuditRepository>();
builder.Services.AddScoped<IAuditRepository>(sp => sp.GetRequiredService<AuditRepository>());
builder.Services.AddScoped(sp => new PurgeExpiredDataHandler(
    sp.GetRequiredService<IExecutionRepository>(),
    sp.GetRequiredService<IAuditRepository>(),
    sp.GetRequiredService<IClock>(),
    sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<DataRetentionOptions>>().Value));

builder.Services.AddScoped(sp => new GetServerTelemetryHandler(
    sp.GetRequiredService<ILinuxSessionDetector>(),
    sp.GetRequiredService<IExecutionQueue>(),
    sp.GetRequiredService<IDeviceRepository>(),
    sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<DataRetentionOptions>>().Value,
    sp.GetRequiredService<IClock>(),
    serverStartTime));


builder.Services.AddSingleton<IClock, MacroPad.Application.Execution.SystemClock>();
builder.Services.AddSingleton<BoundedSerialExecutionQueue>();
builder.Services.AddSingleton<IExecutionQueue>(sp => sp.GetRequiredService<BoundedSerialExecutionQueue>());
builder.Services.AddSingleton<ILinuxSessionDetector, LinuxSessionDetector>();
builder.Services.AddSingleton<IX11NativeDriver, X11NativeDriver>();
builder.Services.AddSingleton<IWaylandPortalClient, XdgDesktopPortalClient>();
builder.Services.AddSingleton<WaylandInputExecutor>();
builder.Services.AddSingleton<X11InputExecutor>();
builder.Services.AddSingleton<FakeInputExecutor>();
builder.Services.AddSingleton<LinuxInputExecutorRouter>();
builder.Services.AddSingleton<IInputExecutor>(sp => sp.GetRequiredService<LinuxInputExecutorRouter>());
builder.Services.AddSingleton<IAutostartService, LinuxAutostartService>();

builder.Services.AddSingleton<ExecutionEventHub>();
builder.Services.AddSingleton<IExecutionEventPublisher>(sp => sp.GetRequiredService<ExecutionEventHub>());
builder.Services.AddSingleton<IExecutionEventSubscriber>(sp => sp.GetRequiredService<ExecutionEventHub>());

builder.Services.AddScoped<RequestExecutionHandler>();
builder.Services.AddScoped<ExecutionWorker>();
builder.Services.AddHostedService<ExecutionHostedService>();
builder.Services.AddHostedService<DataRetentionHostedService>();

builder.Services.AddScoped<DeviceRepository>();
builder.Services.AddScoped<IDeviceRepository>(sp => sp.GetRequiredService<DeviceRepository>());
builder.Services.AddScoped<IDeviceTokenStore, DeviceTokenStore>();
builder.Services.AddScoped<IPairingSessionStore, PairingSessionStore>();

builder.Services.AddSingleton<TokenHasher>();
builder.Services.AddSingleton<ITokenHasher>(sp => sp.GetRequiredService<TokenHasher>());
builder.Services.AddSingleton<DevelopmentDeviceSeeder>();

builder.Services.AddScoped<CreateConfigurationHandler>();
builder.Services.AddScoped<ListConfigurationsHandler>();
builder.Services.AddScoped<UpdateConfigurationHandler>();
builder.Services.AddScoped<DeleteConfigurationHandler>();
builder.Services.AddScoped<DeviceAuthentication>();

builder.Services.AddScoped<CreatePairingSessionHandler>();
builder.Services.AddScoped<ClaimDeviceHandler>();
builder.Services.AddScoped<RevokeDeviceHandler>();
builder.Services.AddScoped<ListDevicesHandler>();

builder.Services.AddScoped<SqliteBackupManager>(sp =>
{
    var options = sp.GetRequiredService<DbContextOptions<MacroPadDbContext>>();
    return new SqliteBackupManager(options);
});
builder.Services.AddScoped<ServerStatusViewModel>();
builder.Services.AddScoped<PairingSessionViewModel>();
builder.Services.AddScoped<DeviceManagerViewModel>();
builder.Services.AddScoped<AutostartViewModel>();
builder.Services.AddScoped<BackupViewModel>();
builder.Services.AddScoped<WaylandWarningViewModel>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MacroPadDbContext>();
    await db.Database.MigrateAsync();
    await db.ApplyOperationalPragmasAsync();
    var seed = await scope.ServiceProvider.GetRequiredService<DevelopmentDeviceSeeder>()
        .SeedAsync(db, app.Environment.EnvironmentName, CancellationToken.None,
            app.Configuration["Development:Token"]);
    if (seed?.RawToken is not null)
        app.Logger.LogInformation("Development device initialized with device id {DeviceId}; bearer token is available through local development configuration", seed.DeviceId);
}

app.UseWebSockets();
app.UseMiddleware<ClientIpRateLimitingMiddleware>();
app.UseAuthentication();
app.UseAuthorization();


app.MapHealthEndpoints();
app.MapConfigurationEndpoints();
app.MapExecutionEndpoints();
app.MapPairingEndpoints();
app.MapWebSocketEndpoints();
app.MapMaintenanceEndpoints();


app.MapGet("/", () => Results.Ok(new { service = "macropad" })).RequireAuthorization();
app.MapGet("/openapi/v1.json", () => Results.Json(new
{
    openapi = "3.0.3",
    info = new { title = "MacroPad API", version = "v1" },
    paths = new { health = new { get = new { summary = "Health check" } }, configurations = new { get = new { } } }
})).RequireAuthorization();

if (args.Contains("--no-gui"))
{
    app.Logger.LogInformation("Running in headless daemon mode (--no-gui specified)");
}

app.Run();

public partial class Program { }
