using System.Text.RegularExpressions;

namespace Loraine_Assn2.Services
{
    public class PasswordValidationService
    {
        public PasswordStrength CheckPasswordStrength(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
                return new PasswordStrength { IsValid = false, Message = "Password is required." };

            var result = new PasswordStrength { IsValid = true };
            var issues = new List<string>();

            if (password.Length < 12)
            {
                result.IsValid = false;
                issues.Add("at least 12 characters");
            }

            if (!Regex.IsMatch(password, @"[a-z]"))
            {
                result.IsValid = false;
                issues.Add("at least one lowercase letter");
            }

            if (!Regex.IsMatch(password, @"[A-Z]"))
            {
                result.IsValid = false;
                issues.Add("at least one uppercase letter");
            }

            if (!Regex.IsMatch(password, @"[0-9]"))
            {
                result.IsValid = false;
                issues.Add("at least one number");
            }

            if (!Regex.IsMatch(password, @"[!@#$%^&*()_+\-=\[\]{};':""\\|,.<>/?]"))
            {
                result.IsValid = false;
                issues.Add("at least one special character");
            }

            if (issues.Any())
            {
                result.Message = "Password must contain " + string.Join(", ", issues) + ".";
            }
            else
            {
                result.Message = "STRONG password!";
            }

            return result;
        }
    }

    public class PasswordStrength
    {
        public bool IsValid { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
