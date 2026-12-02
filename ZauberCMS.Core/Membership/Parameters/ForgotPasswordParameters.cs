using System.ComponentModel.DataAnnotations;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Membership.Validation;

namespace ZauberCMS.Core.Membership.Parameters;

public class ForgotPasswordParameters
{
    [ZauberRequired]
    [ZauberEmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string? Email { get; set; }
    public string? ReturnUrl { get; set; }
}