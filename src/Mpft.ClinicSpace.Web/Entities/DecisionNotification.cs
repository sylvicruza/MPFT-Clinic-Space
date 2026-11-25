using Mpft.ClinicSpace.Web.Enums;

namespace Mpft.ClinicSpace.Web.Entities;

// Durable record of an email to capture after the request decision commits.
public sealed class DecisionNotification
{
    public int RequestId { get; set; }
    public required string Recipient { get; set; }
    public RequestStatus Outcome { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime? CapturedUtc { get; set; }
}
