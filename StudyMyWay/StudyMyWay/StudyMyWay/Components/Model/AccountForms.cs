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

    public static class AccountRules
    {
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
