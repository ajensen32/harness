using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;

namespace Harness.Web;

internal sealed class ValidationErrors : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken token)
    {
        if (exception is not ValidationException invalid) return false;
        await Results.ValidationProblem(invalid.Errors.GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())).ExecuteAsync(context);
        return true;
    }
}
