using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MemeGenerator.Server;

/// <summary>Produces stable API errors without exposing exception details.</summary>
internal static class ApiErrors
{
    /// <summary>Creates a functional Problem Details response.</summary>
    /// <param name="code">Stable localizable error code.</param>
    /// <param name="status">HTTP status.</param>
    /// <returns>The HTTP result.</returns>
    public static IResult Problem(string code, int status = 400)
    {
        return Results.Problem(statusCode: status,
            title: "The operation could not be completed.", extensions: new Dictionary<string, object?>
            { ["code"] = code, ["reference"] = Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N") });
    }
}

/// <summary>Logs unexpected failures once and writes sanitized Problem Details.</summary>
internal sealed class ApiExceptionHandler : IExceptionHandler
{
    private readonly ILogger<ApiExceptionHandler> _logger;

    /// <summary>Creates the central handler.</summary>
    /// <param name="logger">Structured diagnostic logger.</param>
    public ApiExceptionHandler(ILogger<ApiExceptionHandler> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
        {
            context.Response.StatusCode = 499;
            return true;
        }
        var invalid = exception is BadHttpRequestException or System.Text.Json.JsonException or InvalidDataException;
        var reference = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
        if (!invalid) _logger.LogError(exception, "Operation {Operation} failed; reference {Reference}", context.Request.Path, reference);
        context.Response.StatusCode = invalid ? 400 : 500;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = context.Response.StatusCode, Title = "The operation could not be completed.",
            Extensions = { ["code"] = invalid ? "invalid_request" : "unexpected", ["reference"] = reference }
        }, cancellationToken).ConfigureAwait(false);
        return true;
    }
}
