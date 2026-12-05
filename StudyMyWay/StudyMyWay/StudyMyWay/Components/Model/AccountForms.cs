using System.ComponentModel.DataAnnotations;

namespace StudyMyWay.Components.Model
{
    // What the Register page asks for. The rules show next to each box when they aren't met,
    // in the user's language (see ValidationText at the end of this file).
    public class RegisterForm
    {
        [Required(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.PickAUsername))]
        [StringLength(Limits.TextBox, MinimumLength = 3, ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.UsernamesAre3To30Characters))]
        [RegularExpression("^[A-Za-z0-9._-]+$", ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.UseOnlyLettersNumbersDotsDashesAndUnderscores))]
        public string UserName { get; set; } = "";

        [Required(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.EnterYourEmail))]
        [EmailAddress(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.ThatDoesntLookLikeAnEmailAddress))]
        [StringLength(AccountRules.MaxEmailLength, ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.EmailsCanBeUpTo100Characters))]
        public string Email { get; set; } = "";

        [Required(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.ChooseAPassword))]
        [StringLength(AccountRules.MaxPasswordLength, MinimumLength = AccountRules.MinPasswordLength,
            ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.PasswordsAre8To100Characters))]
        public string Password { get; set; } = "";

        [Required(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.TypeYourPasswordAgain))]
        [Compare(nameof(Password), ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.ThePasswordsDontMatch))]
        public string ConfirmPassword { get; set; } = "";
    }

    // What the Login page asks for.
    public class LoginForm
    {
        [Required(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.EnterYourUsernameOrEmail))]
        [StringLength(AccountRules.MaxEmailLength)]
        public string UserNameOrEmail { get; set; } = "";

        [Required(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.EnterYourPassword))]
        public string Password { get; set; } = "";

        public bool RememberMe { get; set; }
    }

    // "Forgot your password?": just the email address.
    public class EmailForm
    {
        [Required(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.EnterYourEmail))]
        [EmailAddress(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.ThatDoesntLookLikeAnEmailAddress))]
        [StringLength(AccountRules.MaxEmailLength, ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.EmailsCanBeUpTo100Characters))]
        public string Email { get; set; } = "";
    }

    // The six-digit code from a confirmation email.
    public class CodeForm
    {
        [Required(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.EnterThe6DigitCodeFromTheEmail))]
        [RegularExpression(AccountRules.CodePattern, ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.TheCodeIs6Numbers))]
        public string Code { get; set; } = "";
    }

    // The code from a reset email, plus the new password twice.
    public class ResetPasswordForm
    {
        [Required(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.EnterThe6DigitCodeFromTheEmail))]
        [RegularExpression(AccountRules.CodePattern, ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.TheCodeIs6Numbers))]
        public string Code { get; set; } = "";

        [Required(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.ChooseANewPassword))]
        [StringLength(AccountRules.MaxPasswordLength, MinimumLength = AccountRules.MinPasswordLength,
            ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.PasswordsAre8To100Characters))]
        public string Password { get; set; } = "";

        [Required(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.TypeYourNewPasswordAgain))]
        [Compare(nameof(Password), ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.ThePasswordsDontMatch))]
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

    // The messages above, in the user's language. Validation attributes can only point to a
    // static property by name, so each message gets one; the English text is the translation key.
    public static class ValidationText
    {
        public static string PickAUsername => SharedResource.Get("Pick a username.");
        public static string UsernamesAre3To30Characters => SharedResource.Get("Usernames are 3 to 30 characters.");
        public static string UseOnlyLettersNumbersDotsDashesAndUnderscores => SharedResource.Get("Use only letters, numbers, dots, dashes and underscores.");
        public static string EnterYourEmail => SharedResource.Get("Enter your email.");
        public static string ThatDoesntLookLikeAnEmailAddress => SharedResource.Get("That doesn't look like an email address.");
        public static string EmailsCanBeUpTo100Characters => SharedResource.Get("Emails can be up to 100 characters.");
        public static string ChooseAPassword => SharedResource.Get("Choose a password.");
        public static string PasswordsAre8To100Characters => SharedResource.Get("Passwords are 8 to 100 characters.");
        public static string TypeYourPasswordAgain => SharedResource.Get("Type your password again.");
        public static string ThePasswordsDontMatch => SharedResource.Get("The passwords don't match.");
        public static string EnterYourUsernameOrEmail => SharedResource.Get("Enter your username or email.");
        public static string EnterYourPassword => SharedResource.Get("Enter your password.");
        public static string EnterThe6DigitCodeFromTheEmail => SharedResource.Get("Enter the 6-digit code from the email.");
        public static string TheCodeIs6Numbers => SharedResource.Get("The code is 6 numbers.");
        public static string ChooseANewPassword => SharedResource.Get("Choose a new password.");
        public static string TypeYourNewPasswordAgain => SharedResource.Get("Type your new password again.");
    }
}
