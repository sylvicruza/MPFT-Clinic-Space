using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Mpft.ClinicSpace.Web.Dtos;
using Mpft.ClinicSpace.Web.Entities;
using Mpft.ClinicSpace.Web.Services.ServiceImpl;

namespace Mpft.ClinicSpace.Web.Services;

public sealed class AccountService(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> users) : IAccountService
{
    public async Task<bool> SignInAsync(string email, string password)
    {
        var result = await signInManager.PasswordSignInAsync(email.Trim(), password,
            isPersistent: false, lockoutOnFailure: true);
        return result.Succeeded;
    }

    public Task SignOutAsync() => signInManager.SignOutAsync();

    public string? GetUserId(ClaimsPrincipal principal) => users.GetUserId(principal);

    public async Task<UserProfile?> GetProfileAsync(ClaimsPrincipal principal)
    {
        var user = await users.GetUserAsync(principal);
        return user is null ? null : new UserProfile(user.Id, user.DisplayName, user.Email ?? "");
    }
}
