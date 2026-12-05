using Harness.Application.Workspace;
using Microsoft.AspNetCore.Diagnostics;

namespace Harness.Web;

internal sealed class WorkspaceErrors : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        string? message = exception switch
        {
            Harness.Domain.Delivery.DeliveryConflict conflict => conflict.Message,
            WorkspaceException error => error.Message,
            UnauthorizedAccessException => "This folder or operation is not accessible.",
            HttpRequestException => "The provider could not be reached.",
            _ => null
        };
        if (message == null) return false;
        await Results.Problem(title: message, statusCode: 409).ExecuteAsync(context);
        return true;
    }
}
