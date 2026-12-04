using System.ComponentModel.DataAnnotations;

namespace StudyMyWay.Components.Model
{
    // What the Register page asks for. The rules show next to each box when they aren't met.
    public class RegisterForm
    {
        [Required(ErrorMessage = "Pick a username.")]
        [StringLength(Limits.TextBox, MinimumLength = 3, ErrorMessage = "Usernames are 3 to 30 characters.")]
        [RegularExpression("^[A-Za-z0-9._-]+$", ErrorMessage = "Use only letters, numbers, dots, dashes and underscores.")]
        public string UserName { get; set; } = "";

        [Required(ErrorMessage = "Enter your email.")]
        [EmailAddress(ErrorMessage = "That doesn't look like an email address.")]
        [StringLength(AccountRules.MaxEmailLength, ErrorMessage = "Emails can be up to 100 characters.")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Choose a password.")]
        [StringLength(AccountRules.MaxPasswordLength, MinimumLength = AccountRules.MinPasswordLength,
            ErrorMessage = "Passwords are 8 to 100 characters.")]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Type your password again.")]
        [Compare(nameof(Password), ErrorMessage = "The passwords don't match.")]
        public string ConfirmPassword { get; set; } = "";
    }

    // What the Login page asks for.
    public class LoginForm
    {
        [Required(ErrorMessage = "Enter your username or email.")]
        [StringLength(AccountRules.MaxEmailLength)]
        public string UserNameOrEmail { get; set; } = "";

        [Required(ErrorMessage = "Enter your password.")]
        public string Password { get; set; } = "";

        public bool RememberMe { get; set; }
    }

    // "Forgot your password?": just the email address.
    public class EmailForm
    {
        [Required(ErrorMessage = "Enter your email.")]
        [EmailAddress(ErrorMessage = "That doesn't look like an email address.")]
        [StringLength(AccountRules.MaxEmailLength, ErrorMessage = "Emails can be up to 100 characters.")]
        public string Email { get; set; } = "";
    }

    // The six-digit code from a confirmation email.
    public class CodeForm
    {
        [Required(ErrorMessage = "Enter the 6-digit code from the email.")]
        [RegularExpression(AccountRules.CodePattern, ErrorMessage = "The code is 6 numbers.")]
        public string Code { get; set; } = "";
    }

    // The code from a reset email, plus the new password twice.
    public class ResetPasswordForm
    {
        [Required(ErrorMessage = "Enter the 6-digit code from the email.")]
        [RegularExpression(AccountRules.CodePattern, ErrorMessage = "The code is 6 numbers.")]
        public string Code { get; set; } = "";

        [Required(ErrorMessage = "Choose a new password.")]
        [StringLength(AccountRules.MaxPasswordLength, MinimumLength = AccountRules.MinPasswordLength,
            ErrorMessage = "Passwords are 8 to 100 characters.")]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Type your new password again.")]
        [Compare(nameof(Password), ErrorMessage = "The passwords don't match.")]
        public string ConfirmPassword { get; set; } = "";
    }

    public static class AccountRules
    {
        // Six digits; a space in the middle ("123 456") is fine too.
        public const string CodePattern = @"^\s*\d{3}\s*\d{3}\s*$";

        // The code as Identity expects it: just the six digits.
        public static string CleanCode(string? code) =>
            new string((code ?? "").Where(char.IsDigit).ToArray());

        public const int MinPasswordLength = 8;
        public const int MaxPasswordLength = 100;
        public const int MaxEmailLength = 100;

        // Where to go after logging in. Only pages inside StudyMyWay are allowed, so a link
        // like ?ReturnUrl=https://evil.example can't send someone to another site.
        public static string SafeReturnUrl(string? returnUrl, string fallback = "initial-login")
        {
            if (string.IsNullOrWhiteSpace(returnUrl)) return fallback;
            var url = returnUrl.Trim();
            var isLocal = url.StartsWith('/') && !url.StartsWith("//") && !url.StartsWith("/\\")
                          && Uri.IsWellFormedUriString(url, UriKind.Relative);
            return isLocal ? url : fallback;
        }
    }
}
