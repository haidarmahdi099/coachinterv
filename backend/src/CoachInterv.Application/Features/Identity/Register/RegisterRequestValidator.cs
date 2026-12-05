
using System.ComponentModel.DataAnnotations;
using CoachInterv.Application.Features.Identity.Common;

namespace CoachInterv.Application.Features.Identity.Register;

public class RegisterRequestValidator
{
    public static List<string> Validate(RegisterRequest request)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.Username) ||
            request.Username.Length < 3 ||
            request.Username.Length > 30)
        {
            errors.Add("Username must contain between 3 and 30 characters.");
        }

        if (string.IsNullOrWhiteSpace(request.Email) ||
            !new EmailAddressAttribute().IsValid(request.Email))
        {
            errors.Add("A valid email address is required.");
        }

        errors.AddRange(PasswordPolicy.Validate(request.Password));

        return errors;
    }
}
