using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace PayLink.Api.Infrastructure.Web;

public static class ApiExceptionMapping
{
    public static int GetStatusCode(Exception exception)
    {
        return exception switch
        {
            ArgumentException => StatusCodes.Status400BadRequest,
            UnauthorizedAccessException => StatusCodes.Status403Forbidden,
            KeyNotFoundException => StatusCodes.Status404NotFound,
            DbUpdateException
            {
                InnerException: PostgresException
                {
                    SqlState: PostgresErrorCodes.UniqueViolation
                }
            } => StatusCodes.Status409Conflict,
            InvalidOperationException =>
                StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status500InternalServerError
        };
    }

    public static string GetDetail(
        Exception exception,
        int statusCode)
    {
        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            return "An unexpected error occurred.";
        }

        if (exception is DbUpdateException)
        {
            return "A record with the same reference already exists.";
        }

        return exception.Message;
    }
}
