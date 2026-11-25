using System.ComponentModel.DataAnnotations;

namespace Mpft.ClinicSpace.Web.ViewModels;

public sealed class SignInInput
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = "";

    [Required, StringLength(128), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}
