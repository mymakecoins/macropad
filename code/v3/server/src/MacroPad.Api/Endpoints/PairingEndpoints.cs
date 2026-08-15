using System.Security.Claims;
using MacroPad.Application.Access;

namespace MacroPad.Api.Endpoints;

public sealed record ClaimDeviceRequestDto(
    Guid SessionId,
    string Pin,
    string RawSecret,
    string DeviceName,
    Guid InstallationId);

public sealed record DeviceSummaryDto(
    Guid Id,
    string Name,
    Guid InstallationId,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? LastSeenAtUtc,
    bool IsRevoked,
    DateTimeOffset? RevokedAtUtc);

public static class PairingEndpoints
{
    public static void MapPairingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // Pairing session endpoints (anônimo / local)
        endpoints.MapPost("/api/v1/pairing/sessions", CreateSessionAsync).AllowAnonymous();
        endpoints.MapPost("/api/pairing/sessions", CreateSessionAsync).AllowAnonymous();

        endpoints.MapPost("/api/v1/pairing/claim", ClaimDeviceAsync).AllowAnonymous();
        endpoints.MapPost("/api/pairing/claim", ClaimDeviceAsync).AllowAnonymous();

        // Device management endpoints (autenticado)
        var devicesV1 = endpoints.MapGroup("/api/v1/devices").RequireAuthorization();
        devicesV1.MapGet("/", ListDevicesAsync);
        devicesV1.MapDelete("/{id:guid}", RevokeDeviceAsync);

        var devices = endpoints.MapGroup("/api/devices").RequireAuthorization();
        devices.MapGet("/", ListDevicesAsync);
        devices.MapDelete("/{id:guid}", RevokeDeviceAsync);
    }

    private static async Task<IResult> CreateSessionAsync(
        CreatePairingSessionHandler handler,
        HttpContext context,
        CancellationToken ct)
    {
        // Certificado / Fingerprint autoassinado ou do host
        var certFingerprint = "SHA256:MACROPAD_LOCAL_CERT_FINGERPRINT";

        var result = await handler.HandleAsync(certFingerprint, ct);
        return Results.Created($"/api/v1/pairing/sessions/{result.SessionId:D}", new
        {
            sessionId = result.SessionId,
            pin = result.Pin,
            rawSecret = result.RawSecret,
            certificateFingerprint = result.CertificateFingerprint,
            expiresAtUtc = result.ExpiresAtUtc
        });
    }

    private static async Task<IResult> ClaimDeviceAsync(
        ClaimDeviceRequestDto? dto,
        ClaimDeviceHandler handler,
        HttpContext context,
        CancellationToken ct)
    {
        if (dto is null || dto.SessionId == Guid.Empty || string.IsNullOrWhiteSpace(dto.Pin) || string.IsNullOrWhiteSpace(dto.RawSecret) || string.IsNullOrWhiteSpace(dto.DeviceName))
        {
            return ProblemDetailsFactory.Create(context, 400, "Validation failed", "SessionId, Pin, RawSecret, and DeviceName are required.", "INVALID_CLAIM_REQUEST");
        }

        try
        {
            var command = new ClaimDeviceCommand(
                dto.SessionId,
                dto.Pin,
                dto.RawSecret,
                dto.DeviceName,
                dto.InstallationId == Guid.Empty ? Guid.NewGuid() : dto.InstallationId);

            var result = await handler.HandleAsync(command, ct);
            return Results.Ok(new
            {
                deviceId = result.DeviceId,
                token = result.RawBearerToken,
                name = result.DeviceName
            });
        }
        catch (InvalidOperationException ex)
        {
            return ProblemDetailsFactory.Create(context, 400, "Pairing Failed", ex.Message, "PAIRING_FAILED");
        }
    }

    private static async Task<IResult> ListDevicesAsync(
        ListDevicesHandler handler,
        CancellationToken ct)
    {
        var devices = await handler.HandleAsync(ct);
        var dtos = devices.Select(d => new DeviceSummaryDto(
            d.Id,
            d.Name,
            d.InstallationId,
            d.CreatedAtUtc,
            d.LastSeenAtUtc,
            d.IsRevoked,
            d.RevokedAtUtc)).ToArray();
        return Results.Ok(dtos);
    }

    private static async Task<IResult> RevokeDeviceAsync(
        Guid id,
        RevokeDeviceHandler handler,
        HttpContext context,
        CancellationToken ct)
    {
        var success = await handler.HandleAsync(id, ct);
        if (!success)
        {
            return ProblemDetailsFactory.Create(context, 404, "Not Found", "Device was not found.", "DEVICE_NOT_FOUND");
        }

        return Results.NoContent();
    }
}
