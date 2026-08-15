using System.Security.Claims;
using System.Text.Json;
using MacroPad.Api.ApiContracts;
using MacroPad.Application.Configuration;
using MacroPad.Application.Abstractions;
using MacroPad.Domain.Configuration;

namespace MacroPad.Api.Endpoints;

public static class ConfigurationEndpoints
{
    public static void MapConfigurationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        MapRoutes(endpoints.MapGroup("/api/configurations").RequireAuthorization());
        MapRoutes(endpoints.MapGroup("/api/v1/configurations").RequireAuthorization());
    }

    private static void MapRoutes(RouteGroupBuilder group)
    {
        group.MapGet("/", ListAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPost("/", CreateAsync);
        group.MapPut("/{id:guid}", UpdateAsync);
        group.MapDelete("/{id:guid}", DeleteAsync);
    }

    private static async Task<IResult> ListAsync(ListConfigurationsHandler handler, CancellationToken ct) =>
        Results.Ok((await handler.HandleAsync(ct)).Select(ConfigurationDtoMapper.FromRecord).ToArray());

    private static async Task<IResult> GetAsync(Guid id, IConfigurationRepository handler, HttpContext context, CancellationToken ct)
    {
        var record = await handler.FindByIdAsync(id, ct);
        if (record is null) return ProblemDetailsFactory.Create(context, 404, "Not Found", "Configuration was not found.", "CONFIGURATION_NOT_FOUND");
        SetVersionHeaders(context, record.Version);
        return Results.Ok(ConfigurationDtoMapper.FromRecord(record));
    }

    private static async Task<IResult> CreateAsync(ConfigurationDto? dto, CreateConfigurationHandler handler, HttpContext context, CancellationToken ct)
    {
        var invalid = Validate(dto, context);
        if (invalid is not null) return invalid;
        var domain = ConfigurationDtoMapper.ToDomain(dto!);
        var validation = ConfigurationRules.Validate(domain);
        if (!validation.IsValid) return ValidationProblem(context, validation);
        var record = await handler.HandleAsync(domain, ct);
        SetVersionHeaders(context, record.Version);
        context.Response.Headers.Location = $"/api/configurations/{record.Id:D}";
        return Results.Created($"/api/configurations/{record.Id:D}", ConfigurationDtoMapper.FromRecord(record));
    }

    private static async Task<IResult> UpdateAsync(Guid id, ConfigurationDto? dto, UpdateConfigurationHandler handler, HttpContext context, CancellationToken ct)
    {
        var invalid = Validate(dto, context);
        if (invalid is not null) return invalid;
        if (!TryGetIfMatch(context, out var expectedVersion))
            return ProblemDetailsFactory.Create(context, 422, "Validation failed", "If-Match must contain a numeric configuration version.", "INVALID_VERSION");
        var domain = ConfigurationDtoMapper.ToDomain(dto!);
        var validation = ConfigurationRules.Validate(domain);
        if (!validation.IsValid) return ValidationProblem(context, validation);
        var result = await handler.HandleAsync(id, domain, expectedVersion, ct);
        if (result.Outcome == ConfigurationUpdateOutcome.NotFound)
            return ProblemDetailsFactory.Create(context, 404, "Not Found", "Configuration was not found.", "CONFIGURATION_NOT_FOUND");
        if (result.Outcome == ConfigurationUpdateOutcome.VersionConflict)
            return ProblemDetailsFactory.Create(context, 409, "Conflict", "The configuration version is stale.", "VERSION_CONFLICT");
        SetVersionHeaders(context, result.Record!.Version);
        return Results.Ok(ConfigurationDtoMapper.FromRecord(result.Record));
    }

    private static async Task<IResult> DeleteAsync(Guid id, DeleteConfigurationHandler handler, HttpContext context, CancellationToken ct)
    {
        if (!await handler.HandleAsync(id, ct))
            return ProblemDetailsFactory.Create(context, 404, "Not Found", "Configuration was not found or is still referenced.", "CONFIGURATION_NOT_FOUND");
        return Results.NoContent();
    }

    private static IResult? Validate(ConfigurationDto? dto, HttpContext context) => dto is null
        ? ProblemDetailsFactory.Create(context, 422, "Validation failed", "The request body is required.", "INVALID_BODY")
        : null;

    private static IResult ValidationProblem(HttpContext context, ConfigurationValidationResult result) =>
        ProblemDetailsFactory.Create(context, 422, "Validation failed", "The configuration is invalid.", "INVALID_CONFIGURATION",
            result.Errors.GroupBy(x => x.Code).ToDictionary(x => x.Key, x => x.Select(e => e.Message).ToArray()));

    private static bool TryGetIfMatch(HttpContext context, out long version)
    {
        version = 0;
        var raw = context.Request.Headers.IfMatch.ToString().Trim().Trim('"');
        return long.TryParse(raw, out version) && version > 0;
    }

    private static void SetVersionHeaders(HttpContext context, long version) =>
        context.Response.Headers.ETag = $"\"{version}\"";
}
