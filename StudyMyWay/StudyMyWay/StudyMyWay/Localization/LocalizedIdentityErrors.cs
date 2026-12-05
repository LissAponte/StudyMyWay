using Microsoft.AspNetCore.Identity;

namespace StudyMyWay
{
    // ASP.NET Identity's own messages (password rules, taken username...) in the user's language.
    // Only the ones this app can show are changed; the rest keep Identity's English wording.
    public sealed class LocalizedIdentityErrors : IdentityErrorDescriber
    {
        private static IdentityError Error(string code, string english, params object?[] args) =>
            new() { Code = code, Description = SharedResource.Get(english, args) };

        public override IdentityError PasswordTooShort(int length) =>
            Error(nameof(PasswordTooShort), "Passwords must be at least {0} characters.", length);

        public override IdentityError PasswordRequiresDigit() =>
            Error(nameof(PasswordRequiresDigit), "Passwords must have at least one number (0-9).");

        public override IdentityError PasswordRequiresLower() =>
            Error(nameof(PasswordRequiresLower), "Passwords must have at least one lowercase letter (a-z).");

        public override IdentityError PasswordRequiresUpper() =>
            Error(nameof(PasswordRequiresUpper), "Passwords must have at least one uppercase letter (A-Z).");

        public override IdentityError DuplicateUserName(string userName) =>
            Error(nameof(DuplicateUserName), "The username {0} is already taken.", userName);

        public override IdentityError DuplicateEmail(string email) =>
            Error(nameof(DuplicateEmail), "The email {0} is already used by another account.", email);

        public override IdentityError InvalidUserName(string? userName) =>
            Error(nameof(InvalidUserName), "Use only letters, numbers, dots, dashes and underscores.");

        public override IdentityError InvalidEmail(string? email) =>
            Error(nameof(InvalidEmail), "That doesn't look like an email address.");

        public override IdentityError InvalidToken() =>
            Error(nameof(InvalidToken), "That code isn't right or has expired. Check the newest email, or send a new code.");

        public override IdentityError ConcurrencyFailure() =>
            Error(nameof(ConcurrencyFailure), "Something changed at the same time. Please try again.");

        public override IdentityError DefaultError() =>
            Error(nameof(DefaultError), "Something went wrong. Please try again.");
    }
}
