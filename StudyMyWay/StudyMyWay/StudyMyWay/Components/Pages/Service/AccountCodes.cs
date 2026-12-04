using Microsoft.AspNetCore.Identity;
using StudyMyWay.Components.Model;

namespace StudyMyWay.Components.Pages.Service
{
    public enum CodeSendResult { Sent, TooSoon, Failed }

    public enum CodeCheckResult { Ok, Wrong, TooManyTries }

    // Six-digit codes for confirming an email and resetting a password.
    // Identity makes and checks the codes (Program.cs sets both to its email code provider);
    // this class adds the emails and the CodeGuard limits so the pages stay short.
    public sealed class AccountCodes
    {
        public const string ConfirmPurpose = "confirm";
        public const string ResetPurpose = "reset";

        private readonly UserManager<AppUser> _users;
        private readonly EmailSender _email;
        private readonly CodeGuard _guard;
        private readonly ILogger<AccountCodes> _log;

        public AccountCodes(UserManager<AppUser> users, EmailSender email, CodeGuard guard, ILogger<AccountCodes> log)
        {
            _users = users;
            _email = email;
            _guard = guard;
            _log = log;
        }

        // For pages that decide not to send (no such account, already confirmed), so it shows in the log.
        public void LogSkipped(string email, string reason) =>
            _log.LogInformation("No code was emailed to {Email}: {Reason}.", email, reason);

        public async Task<CodeSendResult> SendConfirmationAsync(AppUser user)
        {
            if (!_guard.TryStartSend(user.Id, ConfirmPurpose))
            {
                LogSkipped(user.Email, "a confirmation code was already sent less than a minute ago");
                return CodeSendResult.TooSoon;
            }
            var code = await _users.GenerateEmailConfirmationTokenAsync(user);
            var sent = await _email.SendAsync(user.Email, AccountEmailText.ConfirmSubject, AccountEmailText.Confirm(user.UserName, code));
            return sent ? CodeSendResult.Sent : CodeSendResult.Failed;
        }

        public async Task<CodeSendResult> SendResetAsync(AppUser user)
        {
            if (!_guard.TryStartSend(user.Id, ResetPurpose))
            {
                LogSkipped(user.Email, "a reset code was already sent less than a minute ago");
                return CodeSendResult.TooSoon;
            }
            var code = await _users.GeneratePasswordResetTokenAsync(user);
            var sent = await _email.SendAsync(user.Email, AccountEmailText.ResetSubject, AccountEmailText.Reset(user.UserName, code));
            return sent ? CodeSendResult.Sent : CodeSendResult.Failed;
        }

        public Task<bool> SendPasswordChangedAsync(AppUser user) =>
            _email.SendAsync(user.Email, AccountEmailText.PasswordChangedSubject, AccountEmailText.PasswordChanged(user.UserName));

        // Confirms the email if the code is right.
        public async Task<CodeCheckResult> ConfirmAsync(AppUser user, string code)
        {
            if (_guard.TooManyWrong(user.Id, ConfirmPurpose)) return CodeCheckResult.TooManyTries;

            var result = await _users.ConfirmEmailAsync(user, AccountRules.CleanCode(code));
            if (!result.Succeeded)
            {
                _guard.RecordWrong(user.Id, ConfirmPurpose);
                return CodeCheckResult.Wrong;
            }

            _guard.Clear(user.Id, ConfirmPurpose);
            return CodeCheckResult.Ok;
        }

        // Only checks the reset code; the page then calls ResetPasswordAsync with the new password.
        public async Task<CodeCheckResult> CheckResetCodeAsync(AppUser user, string code)
        {
            if (_guard.TooManyWrong(user.Id, ResetPurpose)) return CodeCheckResult.TooManyTries;

            var ok = await _users.VerifyUserTokenAsync(user, _users.Options.Tokens.PasswordResetTokenProvider,
                UserManager<AppUser>.ResetPasswordTokenPurpose, AccountRules.CleanCode(code));
            if (!ok)
            {
                _guard.RecordWrong(user.Id, ResetPurpose);
                return CodeCheckResult.Wrong;
            }
            return CodeCheckResult.Ok;
        }

        public void ClearResetTries(AppUser user) => _guard.Clear(user.Id, ResetPurpose);
    }
}
