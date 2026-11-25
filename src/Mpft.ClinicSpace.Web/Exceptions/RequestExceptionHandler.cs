using Microsoft.AspNetCore.Diagnostics;

namespace Mpft.ClinicSpace.Web.Exceptions;

internal sealed class RequestExceptionHandler(ILogger<RequestExceptionHandler> logger) : IExceptionHandler
{
    public ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        logger.LogError(exception, "Unexpected error processing {RequestMethod}. Reference {ErrorReference}.",
            context.Request.Method, context.TraceIdentifier);

        // The framework re-executes the MVC error action to render the response.
        return ValueTask.FromResult(false);
    }
}
