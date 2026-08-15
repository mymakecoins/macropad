using Microsoft.AspNetCore.Http;

namespace MacroPad.Api;

public static class ProblemDetailsFactory
{
    public static IResult Create(HttpContext context, int status, string title, string detail, string? code = null,
        IReadOnlyDictionary<string, string[]>? errors = null)
    {
        var problem = new Dictionary<string, object?>
        {
            ["type"] = $"https://macropad.local/problems/{(code ?? title).ToLowerInvariant().Replace(' ', '-')}",
            ["title"] = title,
            ["status"] = status,
            ["detail"] = detail,
            ["instance"] = context.Request.Path.ToString()
        };
        if (code is not null) problem["code"] = code;
        if (errors is not null) problem["errors"] = errors;
        return Results.Json(problem, statusCode: status, contentType: "application/problem+json");
    }

    public static IResult Unauthorized(HttpContext context) =>
        Create(context, StatusCodes.Status401Unauthorized, "Unauthorized", "A valid bearer token is required.", "UNAUTHORIZED");
}
