using System.Security.Claims;
using MacroPad.Api.ApiContracts;
using MacroPad.Application.Execution;

namespace MacroPad.Api.Endpoints;

public static class ExecutionEndpoints
{
    public static void MapExecutionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/executions", ExecuteAsync).RequireAuthorization();
        endpoints.MapPost("/api/v1/executions", ExecuteAsync).RequireAuthorization();
    }

    private static async Task<IResult> ExecuteAsync(
        ExecutionRequestDto? dto,
        ClaimsPrincipal principal,
        RequestExecutionHandler handler,
        HttpContext context,
        CancellationToken ct)
    {
        if (dto is null || dto.MacroId == Guid.Empty || dto.RequestId == Guid.Empty)
            return ProblemDetailsFactory.Create(context, 422, "Validation failed", "macroId and requestId are required.", "INVALID_EXECUTION_REQUEST");

        if (!Guid.TryParse(principal.FindFirstValue("device_id"), out var deviceId))
            return ProblemDetailsFactory.Create(context, 401, "Unauthorized", "A valid device identity is required.", "UNAUTHORIZED");

        var result = await handler.HandleAsync(deviceId, dto.RequestId, dto.MacroId, ct);
        return result.Outcome switch
        {
            ExecutionRequestOutcome.Accepted => Results.Accepted($"/api/executions/{dto.RequestId:D}", ExecutionDto.FromRecord(result.Record!)),
            ExecutionRequestOutcome.Duplicate => Results.Ok(ExecutionDto.FromRecord(result.Record!)),
            ExecutionRequestOutcome.MacroNotFound => ProblemDetailsFactory.Create(context, 404, "Not Found", "Macro was not found.", "MACRO_NOT_FOUND"),
            ExecutionRequestOutcome.QueueFull => ProblemDetailsFactory.Create(context, 429, "Too Many Requests", "The execution queue is full.", "QUEUE_FULL"),
            _ => ProblemDetailsFactory.Create(context, 500, "Internal Server Error", "Execution request failed.", "EXECUTION_REQUEST_FAILED")
        };
    }
}
