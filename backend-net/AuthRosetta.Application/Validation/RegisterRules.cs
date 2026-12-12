using System.Text;
using System.Text.RegularExpressions;

namespace AuthRosetta.Application.Validation;

public static class RegisterRules
{
    public const int MaxEmailLength = 256;
    public const int MinPasswordLength = 8;
    public const int MaxPasswordBytes = 72;
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public static void EnsureValid(string? email, string? password)
    {
        var errors = new List<string>();

        var trimmedEmail = email?.Trim();
        if (string.IsNullOrEmpty(trimmedEmail)) 
            errors.Add("Email is required");
        else if (trimmedEmail.Length > MaxEmailLength) 
            errors.Add($"Email must be at most {MaxEmailLength} characters");
        
        if (password is null || password.Length < MinPasswordLength)
            errors.Add($"Password must be at least {MinPasswordLength} characters");
        else if (Encoding.UTF8.GetByteCount(password) > MaxPasswordBytes)
            errors.Add($"Password must be at most {MaxPasswordBytes} bytes");

        if (trimmedEmail is not null && !TextRules.IsStorable(trimmedEmail))
            errors.Add("Email contains invalid characters");

        if (trimmedEmail is not null && !EmailRegex.IsMatch(trimmedEmail))
            errors.Add("Email is not valid");

        if (password is not null && !TextRules.IsStorable(password))
            errors.Add("Password contains invalid characters");

        if (errors.Count > 0)
            throw new RequestValidationException(string.Join("; ", errors));
    }
}
