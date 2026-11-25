using Mpft.ClinicSpace.Web.Enums;

namespace Mpft.ClinicSpace.Web.Entities;

public sealed class ClinicalSpaceRequest
{
    public int Id { get; set; }
    public required string RequesterId { get; set; }
    public ApplicationUser Requester { get; set; } = null!;
    public int BuildingId { get; set; }
    public Building Building { get; set; } = null!;
    public required string CostCode { get; set; }
    public required string BudgetHolderName { get; set; }
    public required string BudgetHolderEmail { get; set; }
    public DateTime StartsUtc { get; set; }
    public DateTime EndsUtc { get; set; }
    public bool RequiresSink { get; set; }
    public bool RequiresClinicalCouch { get; set; }
    public string? AdditionalRequirements { get; set; }
    public required string TermsVersion { get; set; }
    public DateTime SubmittedUtc { get; set; }
    public RequestStatus Status { get; set; }
    public string? DecidedById { get; set; }
    public ApplicationUser? DecidedBy { get; set; }
    public DateTime? DecidedUtc { get; set; }
}
