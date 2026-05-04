using System.Text.Json;

namespace Database_Final.Server.Infrastructure;

public sealed class ApiExceptionMiddleware(
    RequestDelegate next,
    IHostEnvironment hostEnvironment,
    ILogger<ApiExceptionMiddleware> logger)
{
    private readonly JsonSerializerOptions _serializerOptions = new(JsonSerializerDefaults.Web);

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (ApiException exception)
        {
            logger.LogWarning(
                "Handled API exception {Code} with status {StatusCode}: {Message}",
                exception.Code,
                exception.StatusCode,
                exception.Message);

            await WriteErrorAsync(context, exception.StatusCode, exception.Code, exception.Message, exception.Details);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unhandled exception during request processing.");
            var details = hostEnvironment.IsDevelopment() ? new { exception.Message } : null;
            await WriteErrorAsync(
                context,
                StatusCodes.Status500InternalServerError,
                "UNHANDLED_ERROR",
                "An unexpected error occurred.",
                details);
        }
    }

    private async Task WriteErrorAsync(HttpContext context, int statusCode, string code, string message, object? details)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var payload = new
        {
            error = new
            {
                code,
                message,
                details
            }
        };

        await JsonSerializer.SerializeAsync(context.Response.Body, payload, _serializerOptions);
    }
}
