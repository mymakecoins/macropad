namespace MacroPad.Api.Endpoints;

public static class HealthEndpoints
{
    public static void MapHealthEndpoints(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
}
