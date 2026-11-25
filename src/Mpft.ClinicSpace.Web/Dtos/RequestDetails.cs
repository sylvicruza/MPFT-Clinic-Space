using Mpft.ClinicSpace.Web.Enums;

namespace Mpft.ClinicSpace.Web.Dtos;

public sealed record RequestDetails(
    int Id, RequestStatus Status, string Region, string Site, string Building, DateTime StartsUtc, DateTime EndsUtc,
    string RequesterName, string? RequesterEmail, string CostCode, string BudgetHolderName, string BudgetHolderEmail,
    bool RequiresSink, bool RequiresClinicalCouch, string? AdditionalRequirements, DateTime SubmittedUtc,
    DateTime? DecidedUtc, string? DecidedByName, string TermsVersion)
{
    public DateTime LastUpdatedUtc => DecidedUtc ?? SubmittedUtc;
}
