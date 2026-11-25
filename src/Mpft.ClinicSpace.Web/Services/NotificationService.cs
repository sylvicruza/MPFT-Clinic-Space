using Mpft.ClinicSpace.Web.Repositories;
using Mpft.ClinicSpace.Web.Services.ServiceImpl;

namespace Mpft.ClinicSpace.Web.Services;

public sealed class NotificationService(
    INotificationRepository notifications,
    INotificationWriter writer,
    TimeProvider clock,
    ILogger<NotificationService> logger) : INotificationService
{
    public async Task<bool> TryCaptureAsync(int requestId, CancellationToken cancellationToken)
    {
        var item = await notifications.FindAsync(requestId, cancellationToken);
        if (item.CapturedUtc.HasValue) return true;

        try
        {
            await writer.WriteAsync(item, cancellationToken);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(error, "Email capture for request {ClinicRequestId} remains pending.", requestId);
            return false;
        }

        await notifications.MarkCapturedAsync(requestId, clock.GetUtcNow().UtcDateTime, cancellationToken);
        logger.LogInformation("Email captured for request {ClinicRequestId}.", requestId);
        return true;
    }

    public async Task RetryPendingAsync(CancellationToken cancellationToken = default)
    {
        foreach (var requestId in await notifications.PendingRequestIdsAsync(cancellationToken))
            await TryCaptureAsync(requestId, cancellationToken);
    }
}
