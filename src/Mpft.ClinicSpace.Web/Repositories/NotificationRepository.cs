using Microsoft.EntityFrameworkCore;
using Mpft.ClinicSpace.Web.Data;
using Mpft.ClinicSpace.Web.Entities;

namespace Mpft.ClinicSpace.Web.Repositories;

public sealed class NotificationRepository(ApplicationDbContext db) : INotificationRepository
{
    public Task<DecisionNotification> FindAsync(int requestId, CancellationToken cancellationToken) =>
        db.DecisionNotifications.AsNoTracking().SingleAsync(notification => notification.RequestId == requestId, cancellationToken);

    public Task<List<int>> PendingRequestIdsAsync(CancellationToken cancellationToken) =>
        db.DecisionNotifications.AsNoTracking().Where(notification => notification.CapturedUtc == null)
            .OrderBy(notification => notification.RequestId).Select(notification => notification.RequestId)
            .ToListAsync(cancellationToken);

    public Task MarkCapturedAsync(int requestId, DateTime capturedUtc, CancellationToken cancellationToken) =>
        db.DecisionNotifications.Where(notification => notification.RequestId == requestId && notification.CapturedUtc == null)
            .ExecuteUpdateAsync(update => update.SetProperty(notification => notification.CapturedUtc, capturedUtc), cancellationToken);
}
