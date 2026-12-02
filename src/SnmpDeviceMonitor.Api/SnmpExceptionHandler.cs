using Lextm.SharpSnmpLib.Messaging;
using Microsoft.AspNetCore.Diagnostics;
using SnmpDeviceMonitor.Core;

namespace SnmpDeviceMonitor.Api;

/// <summary>
/// Maps SNMP failures to HTTP status codes. The API acts as a gateway to the devices,
/// so a device that does not answer is a 504 and a device that answers with an
/// SNMP error is a 502, not a generic 500.
/// </summary>
internal sealed class SnmpExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            SnmpTimeoutException => (StatusCodes.Status504GatewayTimeout, "Device did not respond"),
            ErrorException => (StatusCodes.Status502BadGateway, "Device returned an SNMP error"),
            _ => (0, null),
        };

        if (status == 0)
        {
            return false; // not ours: the default handler returns a 500
        }

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = { Status = status, Title = title, Detail = exception.Message },
        });
    }
}