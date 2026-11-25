using Microsoft.AspNetCore.Identity;

namespace Mpft.ClinicSpace.Web.Entities;

public sealed class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = "";
}
