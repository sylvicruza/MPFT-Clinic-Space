using Mpft.ClinicSpace.Web.Enums;

namespace Mpft.ClinicSpace.Web.Dtos;

public sealed record RequestSummary(
    int Id, string RequesterName, string BuildingName, DateTime StartsUtc,
    DateTime SubmittedUtc, DateTime? DecidedUtc, RequestStatus Status)
{
    public DateTime LastUpdatedUtc => DecidedUtc ?? SubmittedUtc;
}
