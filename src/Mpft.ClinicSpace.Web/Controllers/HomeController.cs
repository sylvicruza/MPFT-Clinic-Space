using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Mpft.ClinicSpace.Web.Security;
using Mpft.ClinicSpace.Web.ViewModels;

namespace Mpft.ClinicSpace.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        if (User.IsInRole(ClinicRoles.Administrator))
            return RedirectToAction(nameof(AdminController.Index), "Admin");
        if (User.IsInRole(ClinicRoles.Requester))
            return RedirectToAction(nameof(RequestsController.Index), "Requests");

        return User.Identity?.IsAuthenticated == true
            ? Forbid()
            : RedirectToAction(nameof(AccountController.SignIn), "Account");
    }

    public IActionResult Problem(int status)
    {
        return status == 404 ? View("NotFound") : new EmptyResult();
    }

    // Exception handling re-executes the original HTTP method, including POST.
    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        if (HttpContext.Features.Get<IExceptionHandlerPathFeature>() is null)
            return NotFound();

        return View("UnexpectedError", new ErrorViewModel { RequestId = HttpContext.TraceIdentifier });
    }
}
