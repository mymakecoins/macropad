using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Text.Encodings.Web;
using System.Text.Json;
using MacroPad.Application.Access;
using MacroPad.Application.Abstractions;
using MacroPad.Infrastructure.Security;

namespace MacroPad.Api.Authentication;

public sealed class DevelopmentBearerAuthenticationHandler(
    IDeviceTokenStore tokenStore,
    TokenHasher hasher,
    ILogger<DevelopmentBearerAuthenticationHandler> logger,
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory loggerFactory,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, loggerFactory, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var values) || values.Count != 1)
            return AuthenticateResult.NoResult();

        var header = values[0];
        if (string.IsNullOrWhiteSpace(header) || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var token = header["Bearer ".Length..].Trim();
        if (token.Length == 0 || token.Any(char.IsWhiteSpace) || Request.Query.ContainsKey("token"))
            return AuthenticateResult.Fail("Invalid bearer token.");

        string hash;
        try { hash = hasher.Hash(token); }
        catch (ArgumentException) { return AuthenticateResult.Fail("Invalid bearer token."); }

        var device = await tokenStore.FindByTokenHashAsync(hash, Context.RequestAborted);
        if (device is null)
        {
            logger.LogWarning("Bearer authentication failed for an unrecognized token hash prefix {HashPrefix}", hash[..8]);
            return AuthenticateResult.Fail("Invalid bearer token.");
        }

        var identity = new ClaimsIdentity(Scheme.Name);
        identity.AddClaim(new Claim("device_id", device.DeviceId.ToString("D")));
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, device.DeviceId.ToString("D")));
        Context.Items["DeviceId"] = device.DeviceId;
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name));
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        Response.ContentType = "application/problem+json";
        await JsonSerializer.SerializeAsync(Response.Body, new
        {
            type = "https://macropad.local/problems/unauthorized",
            title = "Unauthorized",
            status = 401,
            detail = "A valid bearer token is required.",
            code = "UNAUTHORIZED",
            instance = Request.Path.ToString()
        });
    }
}

public sealed class DevelopmentBearerAuthenticationOptions : AuthenticationSchemeOptions;
