using Mpft.ClinicSpace.Web.Entities;

namespace Mpft.ClinicSpace.Web.Services.ServiceImpl;

public interface INotificationWriter
{
    Task WriteAsync(DecisionNotification notification, CancellationToken cancellationToken);
}
