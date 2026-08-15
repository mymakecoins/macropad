using MacroPad.Application.Telemetry;
using MacroPad.Api.Services;
using Microsoft.AspNetCore.Builder;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace MacroPad.Api.Endpoints;

public static class HealthEndpoints
{
    public static void MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/health", async (GetServerTelemetryHandler telemetryHandler, CancellationToken ct) =>
        {
            var telemetry = await telemetryHandler.GetTelemetryAsync(ct);
            return telemetry.Status == "ok"
                ? Results.Ok(telemetry)
                : Results.Json(telemetry, statusCode: StatusCodes.Status503ServiceUnavailable);
        }).AllowAnonymous().WithSummary("Public Server Health & Telemetry Check");
    }
}
