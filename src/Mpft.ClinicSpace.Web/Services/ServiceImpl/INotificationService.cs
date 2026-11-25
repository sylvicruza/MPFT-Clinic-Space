namespace Mpft.ClinicSpace.Web.Services.ServiceImpl;

public interface INotificationService
{
    Task<bool> TryCaptureAsync(int requestId, CancellationToken cancellationToken);
    Task RetryPendingAsync(CancellationToken cancellationToken = default);
}
