using System.Globalization;
using System.Net.Mail;
using System.Text;
using Mpft.ClinicSpace.Web.Entities;
using Mpft.ClinicSpace.Web.Services.ServiceImpl;

namespace Mpft.ClinicSpace.Web.Helpers;

public sealed class FileNotificationWriter(IWebHostEnvironment environment, IConfiguration configuration) : INotificationWriter
{
    public async Task WriteAsync(DecisionNotification notification, CancellationToken cancellationToken)
    {
        var directory = Path.GetFullPath(configuration["Notifications:CaptureDirectory"] ?? "App_Data/notifications",
            environment.ContentRootPath);
        Directory.CreateDirectory(directory);
        var file = Path.Combine(directory, $"request-{notification.RequestId}.eml");
        var temporary = Path.Combine(directory, $".{Guid.NewGuid():N}.tmp");
        var date = DateTime.SpecifyKind(notification.CreatedUtc, DateTimeKind.Utc).ToString("r", CultureInfo.InvariantCulture);
        var recipient = new MailAddress(notification.Recipient).Address;
        var message = string.Join("\r\n",
            "From: MPFT Clinic Space <clinic-space@example.invalid>",
            $"To: {recipient}",
            $"Date: {date}",
            $"Subject: Clinic space request #{notification.RequestId} {notification.Outcome.ToString().ToLowerInvariant()}",
            "MIME-Version: 1.0",
            "Content-Type: text/plain; charset=utf-8",
            "",
            $"Your clinical space request #{notification.RequestId} was {notification.Outcome.ToString().ToLowerInvariant()}.",
            "Sign in to MPFT Clinic Space and open My Requests to view the decision.",
            "");

        try
        {
            // Publish a complete file, using the same destination if capture is retried.
            await File.WriteAllTextAsync(temporary, message, new UTF8Encoding(false), cancellationToken);
            File.Move(temporary, file, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}
