using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace PayLink.Api.Infrastructure.Web;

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
            !IPAddress.IsLoopback(ip) ||
            !http.Request.IsHttps)
        {
            context.Result = new NotFoundResult();
        }
    }
}
