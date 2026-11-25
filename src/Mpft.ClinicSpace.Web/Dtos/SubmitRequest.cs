namespace Mpft.ClinicSpace.Web.Dtos;

public sealed record SubmitRequest(string RequesterId, string CostCode, string BudgetHolderName, string BudgetHolderEmail,
    int RegionId, int SiteId, int BuildingId, DateTime StartsLocal, DateTime EndsLocal,
    bool RequiresSink, bool RequiresClinicalCouch, string? AdditionalRequirements, bool AcceptsTerms);
