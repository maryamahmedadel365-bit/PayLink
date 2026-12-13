using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace PayLink.Api.Features.AccountsWallet.Controllers;

public sealed class LocalDemoAttribute : ActionFilterAttribute
{
    public LocalDemoAttribute()
    {
        Order = int.MinValue;
    }

    public override void OnActionExecuting(
        ActionExecutingContext context)
    {
        var http = context.HttpContext;

        var environment = http.RequestServices
            .GetRequiredService<IWebHostEnvironment>();

        var config = http.RequestServices
            .GetRequiredService<IConfiguration>();

        var ip = http.Connection.RemoteIpAddress;

        if (ip?.IsIPv4MappedToIPv6 == true)
        {
            ip = ip.MapToIPv4();
        }

        if (!environment.IsDevelopment() ||
            !config.GetValue<bool>("PayLink:EnableLocalDemo") ||
            ip == null ||
            !IPAddress.IsLoopback(ip))
        {
            context.Result = new NotFoundResult();
        }
    }

    public override void OnActionExecuted(
        ActionExecutedContext context)
    {
        if (context.Exception == null)
        {
            return;
        }

        int status = context.Exception switch
        {
            ArgumentException => 400,
            UnauthorizedAccessException => 403,
            KeyNotFoundException => 404,
            InvalidOperationException => 409,

            DbUpdateException
            {
                InnerException: PostgresException
                {
                    SqlState: PostgresErrorCodes.UniqueViolation
                }
            } => 409,

            _ => 500
        };

        if (status == 500)
        {
            return;
        }

        var message = context.Exception is DbUpdateException
            ? "A record with the same reference already exists."
            : context.Exception.Message;

        context.Result = new ObjectResult(new
        {
            message
        })
        {
            StatusCode = status
        };

        context.ExceptionHandled = true;
    }
}