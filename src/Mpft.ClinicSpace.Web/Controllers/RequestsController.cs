using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Mpft.ClinicSpace.Web.Dtos;
using Mpft.ClinicSpace.Web.Enums;
using Mpft.ClinicSpace.Web.Security;
using Mpft.ClinicSpace.Web.Services.ServiceImpl;
using Mpft.ClinicSpace.Web.ViewModels;

namespace Mpft.ClinicSpace.Web.Controllers;

[Authorize(Roles = ClinicRoles.Requester)]
[Route("requests")]
public sealed class RequestsController(
    IRequestService requests,
    ILocationService locations,
    IAccountService accounts) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (accounts.GetUserId(User) is not { } userId) return Forbid();
        return View(await requests.MyRequestsAsync(userId, cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        if (accounts.GetUserId(User) is not { } userId) return Forbid();
        var request = await requests.MyRequestAsync(id, userId, cancellationToken);
        return request is null ? NotFound() : View(request);
    }

    [HttpGet("new")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var requester = await accounts.GetProfileAsync(User);
        if (requester is null) return Forbid();

        var input = new CreateRequestInput();
        await PopulateFormAsync(input, requester, cancellationToken);
        return View(input);
    }

    [HttpPost("new")]
    public async Task<IActionResult> Create(CreateRequestInput input, string? intent, CancellationToken cancellationToken)
    {
        var requester = await accounts.GetProfileAsync(User);
        if (requester is null) return Forbid();

        if (intent == "locations")
        {
            // The location refresh also works without JavaScript and must never submit a request.
            ModelState.Clear();
            await PopulateFormAsync(input, requester, cancellationToken);
            return View(input);
        }

        if (ModelState.IsValid)
        {
            var result = await requests.SubmitAsync(new SubmitRequest(
                requester.Id, input.CostCode, input.BudgetHolderName, input.BudgetHolderEmail,
                input.RegionId!.Value, input.SiteId!.Value, input.BuildingId!.Value,
                input.StartsLocal!.Value, input.EndsLocal!.Value, input.RequiresSink!.Value,
                input.RequiresClinicalCouch!.Value, input.AdditionalRequirements, input.AcceptsTerms), cancellationToken);
            if (result.RequestId is int id)
            {
                TempData["Success"] = $"Request #{id} submitted.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
            {
                var (field, message) = ErrorFor(error);
                ModelState.AddModelError(field, message);
            }
        }

        await PopulateFormAsync(input, requester, cancellationToken);
        return View(input);
    }

    [HttpGet("locations/sites")]
    public async Task<IActionResult> Sites(int regionId, CancellationToken cancellationToken) =>
        Json(await locations.SitesAsync(regionId, cancellationToken));

    [HttpGet("locations/buildings")]
    public async Task<IActionResult> Buildings(int siteId, CancellationToken cancellationToken) =>
        Json(await locations.BuildingsAsync(siteId, cancellationToken));

    private static (string Field, string Message) ErrorFor(SubmissionError error)
    {
        const string clockChange = "This UK local time is skipped or repeated when the clocks change. Choose a different time.";
        return error switch
        {
            SubmissionError.InvalidStart => (nameof(CreateRequestInput.StartsLocal), clockChange),
            SubmissionError.InvalidEnd => (nameof(CreateRequestInput.EndsLocal), clockChange),
            SubmissionError.EndBeforeStart => (nameof(CreateRequestInput.EndsLocal), "The end must be after the start."),
            SubmissionError.MissingTerms => (nameof(CreateRequestInput.AcceptsTerms), "Accept the terms before submitting."),
            SubmissionError.InvalidLocation => (nameof(CreateRequestInput.BuildingId), "Choose a building within the selected site and region."),
            _ => throw new ArgumentOutOfRangeException(nameof(error))
        };
    }

    private async Task PopulateFormAsync(CreateRequestInput input, UserProfile user, CancellationToken cancellationToken)
    {
        input.RequesterName = user.DisplayName;
        input.RequesterEmail = user.Email;
        var options = await locations.GetFormOptionsAsync(input.RegionId, input.SiteId, cancellationToken);
        input.Regions = SelectOptions(options.Regions);
        input.Sites = SelectOptions(options.Sites);
        input.Buildings = SelectOptions(options.Buildings);
    }

    private static List<SelectListItem> SelectOptions(IEnumerable<LocationOption> options) =>
        options.Select(option => new SelectListItem(option.Name, option.Id.ToString())).ToList();
}
