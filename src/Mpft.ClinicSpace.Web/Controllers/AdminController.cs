using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mpft.ClinicSpace.Web.Dtos;
using Mpft.ClinicSpace.Web.Enums;
using Mpft.ClinicSpace.Web.Security;
using Mpft.ClinicSpace.Web.Services.ServiceImpl;
using Mpft.ClinicSpace.Web.ViewModels;

namespace Mpft.ClinicSpace.Web.Controllers;

[Authorize(Roles = ClinicRoles.Administrator)]
[Route("admin/requests")]
public sealed class AdminController(IRequestService requests, IAccountService accounts) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, RequestStatus? status, RequestSort sort, CancellationToken cancellationToken)
    {
        search = search?.Trim();
        if (search?.Length > AdminQueueViewModel.MaxSearchLength)
            search = search[..AdminQueueViewModel.MaxSearchLength];
        var options = new RequestListOptions(search, status is { } value && Enum.IsDefined(value) ? value : null,
            Enum.IsDefined(sort) ? sort : RequestSort.NewestSubmitted);
        return View(new AdminQueueViewModel(options, await requests.AdminRequestsAsync(options, cancellationToken)));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var request = await requests.AdminRequestAsync(id, cancellationToken);
        return request is null ? NotFound() : View(request);
    }

    [HttpPost("{id:int}/decision")]
    public async Task<IActionResult> Decide(int id, string? outcome, CancellationToken cancellationToken)
    {
        RequestStatus? status = outcome switch
        {
            "accept" => RequestStatus.Accepted,
            "reject" => RequestStatus.Rejected,
            _ => null
        };
        if (status is not { } decision) return BadRequest();
        if (accounts.GetUserId(User) is not { } administratorId) return Forbid();

        var result = await requests.DecideAsync(id, administratorId, decision, cancellationToken);
        switch (result)
        {
            case DecisionResult.NotFound: return NotFound();
            case DecisionResult.AlreadyDecided:
                TempData["Warning"] = "This request already has a decision.";
                break;
            case DecisionResult.NotificationPending:
                TempData["Warning"] = $"Request {decision.ToString().ToLowerInvariant()}. Email capture is pending and will be retried when the development app restarts.";
                break;
            default:
                TempData["Success"] = $"Request {decision.ToString().ToLowerInvariant()}. A local email copy was captured.";
                break;
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}
