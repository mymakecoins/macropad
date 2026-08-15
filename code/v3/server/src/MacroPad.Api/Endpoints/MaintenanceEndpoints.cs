using MacroPad.Application.Abstractions;
using MacroPad.Application.Maintenance;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace MacroPad.Api.Endpoints;

public static class MaintenanceEndpoints
{
    public static IEndpointRouteBuilder MapMaintenanceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/admin/maintenance").RequireAuthorization();

        group.MapPost("/purge", async (PurgeExpiredDataHandler handler, CancellationToken ct) =>
        {
            var result = await handler.ExecuteAsync(ct);
            return Results.Ok(result);
        }).WithSummary("Purge expired execution requests and audit logs");

        group.MapGet("/audit", async (IAuditRepository auditRepo, int? limit, CancellationToken ct) =>
        {
            var count = Math.Clamp(limit ?? 50, 1, 500);
            var logs = await auditRepo.GetRecentLogsAsync(count, ct);
            return Results.Ok(logs);
        }).WithSummary("Get recent audit logs");

        return endpoints;
    }
}
