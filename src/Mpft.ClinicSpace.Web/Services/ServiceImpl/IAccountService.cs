using System.Security.Claims;
using Mpft.ClinicSpace.Web.Dtos;

namespace Mpft.ClinicSpace.Web.Services.ServiceImpl;

public interface IAccountService
{
    Task<bool> SignInAsync(string email, string password);
    Task SignOutAsync();
    string? GetUserId(ClaimsPrincipal principal);
    Task<UserProfile?> GetProfileAsync(ClaimsPrincipal principal);
}
