namespace Backend.Middleware;

// When the database refuses because the monthly limit is used up, answer 503 with a calm message.
// Any other error keeps its normal handling.
public class DatabaseRestingMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex) when (IsQuotaError(ex))
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsJsonAsync(new
            {
                code = "database_resting",
                error = "This app is resting and will be back soon."
            });
        }
    }

    private static bool IsQuotaError(Exception ex)
    {
        for (var current = ex; current != null; current = current.InnerException)
        {
            var message = current.Message;
            if (message.Contains("exceeded", StringComparison.OrdinalIgnoreCase) &&
                message.Contains("quota", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
}
