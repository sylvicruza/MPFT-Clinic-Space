using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mpft.ClinicSpace.Web.Services.ServiceImpl;
using Mpft.ClinicSpace.Web.ViewModels;

namespace Mpft.ClinicSpace.Web.Controllers;

public sealed class AccountController(IAccountService accounts) : Controller
{
    [AllowAnonymous, HttpGet("/sign-in")]
    public IActionResult SignIn(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction(nameof(HomeController.Index), "Home");

        return View(new SignInInput { ReturnUrl = returnUrl });
    }

    [AllowAnonymous, HttpPost("/sign-in")]
    public async Task<IActionResult> SignIn(SignInInput input)
    {
        if (!ModelState.IsValid)
            return View(input);

        if (await accounts.SignInAsync(input.Email, input.Password))
            return Url.IsLocalUrl(input.ReturnUrl)
                ? LocalRedirect(input.ReturnUrl!)
                : RedirectToAction(nameof(HomeController.Index), "Home");

        ModelState.AddModelError("", "Sign-in failed. Check your email and password or try again later.");
        return View(input);
    }

    [Authorize, HttpPost("/sign-out")]
    public async Task<IActionResult> SignOutCurrentUser()
    {
        await accounts.SignOutAsync();
        return RedirectToAction(nameof(SignIn));
    }

    [AllowAnonymous, HttpGet("/access-denied")]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }
}
