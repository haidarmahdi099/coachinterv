namespace CoachInterv.Application.Features.Identity.Common;

public static class PasswordPolicy
{
    public const int MinimumLength = 8;

    public static List<string> Validate(string? password)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(password) ||
            password.Length < MinimumLength)
        {
            errors.Add(
                $"Password must contain at least {MinimumLength} characters.");
        }

        return errors;
    }
}