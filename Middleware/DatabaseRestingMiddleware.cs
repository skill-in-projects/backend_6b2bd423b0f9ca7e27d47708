using System.Text.Json;
using Npgsql;

namespace Backend.Middleware;

/// <summary>
/// Answers 503 "database_resting" when the database refuses because the project is over its monthly limit.
/// Every other error passes through unchanged.
/// </summary>
public class DatabaseRestingMiddleware
{
    private readonly RequestDelegate _next;

    public DatabaseRestingMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex) when (IsDatabaseQuotaError(ex) && !context.Response.HasStarted)
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                code = "database_resting",
                error = "This app is resting and will be back soon.",
            }));
        }
    }

    private static bool IsDatabaseQuotaError(Exception ex)
    {
        for (var current = ex; current != null; current = current.InnerException)
        {
            if (current is NpgsqlException &&
                current.Message.Contains("exceeded", StringComparison.OrdinalIgnoreCase) &&
                current.Message.Contains("quota", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
}
