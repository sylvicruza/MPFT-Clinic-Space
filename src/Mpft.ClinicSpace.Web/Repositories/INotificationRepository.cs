using Mpft.ClinicSpace.Web.Entities;

namespace Mpft.ClinicSpace.Web.Repositories;

public interface INotificationRepository
{
    Task<DecisionNotification> FindAsync(int requestId, CancellationToken cancellationToken);
    Task<List<int>> PendingRequestIdsAsync(CancellationToken cancellationToken);
    Task MarkCapturedAsync(int requestId, DateTime capturedUtc, CancellationToken cancellationToken);
}
