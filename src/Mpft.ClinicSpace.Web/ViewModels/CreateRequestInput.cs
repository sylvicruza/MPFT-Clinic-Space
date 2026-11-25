using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Mpft.ClinicSpace.Web.ViewModels;

public sealed class CreateRequestInput
{
    [Required, StringLength(50), Display(Name = "Cost code")]
    public string CostCode { get; set; } = "";

    [Required, StringLength(150), Display(Name = "Budget holder name")]
    public string BudgetHolderName { get; set; } = "";

    [Required, EmailAddress, StringLength(254), Display(Name = "Budget holder email")]
    public string BudgetHolderEmail { get; set; } = "";

    [Required, Display(Name = "Region")]
    public int? RegionId { get; set; }

    [Required, Display(Name = "Site")]
    public int? SiteId { get; set; }

    [Required, Display(Name = "Building")]
    public int? BuildingId { get; set; }

    [Required, Display(Name = "Start date and time")]
    public DateTime? StartsLocal { get; set; }

    [Required, Display(Name = "End date and time")]
    public DateTime? EndsLocal { get; set; }

    [Required(ErrorMessage = "Choose whether you need a sink.")]
    public bool? RequiresSink { get; set; }

    [Required(ErrorMessage = "Choose whether you need a clinical couch.")]
    public bool? RequiresClinicalCouch { get; set; }

    [StringLength(1000), Display(Name = "Additional requirements (optional)")]
    public string? AdditionalRequirements { get; set; }

    public bool AcceptsTerms { get; set; }

    [BindNever]
    public string RequesterName { get; set; } = "";

    [BindNever]
    public string RequesterEmail { get; set; } = "";

    [BindNever]
    public List<SelectListItem> Regions { get; set; } = [];

    [BindNever]
    public List<SelectListItem> Sites { get; set; } = [];

    [BindNever]
    public List<SelectListItem> Buildings { get; set; } = [];
}
