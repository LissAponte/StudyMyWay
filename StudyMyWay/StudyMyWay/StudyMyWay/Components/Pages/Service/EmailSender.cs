using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace StudyMyWay.Components.Pages.Service
{
    // Email settings. Host, Port and FromName live in appsettings.json.
    // SmtpUser and SmtpPassword are secret: put them in User Secrets on your computer,
    // and in environment variables (Email__SmtpUser, Email__SmtpPassword) when deployed.
    public sealed class EmailSettings
    {
        public string Host { get; set; } = "smtp.gmail.com";
        public int Port { get; set; } = 587;
        public string FromName { get; set; } = "StudyMyWay";
        public string? SmtpUser { get; set; }
        public string? SmtpPassword { get; set; }

        public bool IsConfigured => !string.IsNullOrWhiteSpace(SmtpUser) && !string.IsNullOrWhiteSpace(SmtpPassword);

        // The address to log in with, without stray spaces.
        public string CleanUser => (SmtpUser ?? "").Trim();

        // Google shows App Passwords as "abcd efgh ijkl mnop", but the spaces aren't part of it,
        // so for Gmail they're removed. Other mail servers get the password exactly as written.
        public string CleanPassword =>
            Host.Trim().EndsWith("gmail.com", StringComparison.OrdinalIgnoreCase)
                ? new string((SmtpPassword ?? "").Where(c => !char.IsWhiteSpace(c)).ToArray())
                : SmtpPassword ?? "";
    }

    // Sends plain-text emails through SMTP (Gmail by default).
    // Until SmtpUser and SmtpPassword are set, nothing is sent: the email is written to the
    // log instead (Visual Studio's Output window / the console), so codes can be tested locally.
    public sealed class EmailSender
    {
        // IOptionsMonitor (not IOptions) so edits to User Secrets are picked up without restarting the app.
        private readonly IOptionsMonitor<EmailSettings> _settings;
        private readonly ILogger<EmailSender> _log;

        public EmailSender(IOptionsMonitor<EmailSettings> settings, ILogger<EmailSender> log)
        {
            _settings = settings;
            _log = log;
        }

        // True if the email was sent (or logged, when email isn't set up). False if sending failed.
        public async Task<bool> SendAsync(string to, string subject, string body)
        {
            var settings = _settings.CurrentValue;
            if (!settings.IsConfigured)
            {
                _log.LogWarning("Email isn't set up yet, so this email was NOT sent. It would have said:\nTo: {To}\nSubject: {Subject}\n\n{Body}",
                    to, subject, body);
                return true;
            }

            // Never logs the password itself, only its length, to help spot a wrong or old one.
            // A Google App Password is exactly 16 letters.
            _log.LogInformation("Sending \"{Subject}\" to {To} from {From} through {Host}:{Port} (password is {Length} characters).",
                subject, to, settings.CleanUser, settings.Host, settings.Port, settings.CleanPassword.Length);

            try
            {
                using var message = new MailMessage
                {
                    From = new MailAddress(settings.CleanUser, settings.FromName),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = false,
                };
                message.To.Add(new MailAddress(to));

                using var smtp = new SmtpClient(settings.Host.Trim(), settings.Port)
                {
                    EnableSsl = true,   // STARTTLS on port 587
                    UseDefaultCredentials = false,
                    DeliveryMethod = SmtpDeliveryMethod.Network,
                    Credentials = new NetworkCredential(settings.CleanUser, settings.CleanPassword),
                };
                await smtp.SendMailAsync(message);
                _log.LogInformation("Gmail accepted the email \"{Subject}\" to {To}. If it doesn't arrive, check that inbox's spam folder.",
                    subject, to);
                return true;
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Couldn't send the email \"{Subject}\" to {To}.", subject, to);
                return false;
            }
        }
    }

    // The words of each email, kept apart from the sending so they're easy to change and test.
    public static class AccountEmailText
    {
        public const string ConfirmSubject = "Your StudyMyWay confirmation code";
        public const string ResetSubject = "Your StudyMyWay password reset code";
        public const string PasswordChangedSubject = "Your StudyMyWay password was changed";

        public static string Confirm(string userName, string code) =>
            $"Hi {userName},\n\n" +
            $"Welcome to StudyMyWay! Your confirmation code is:\n\n    {code}\n\n" +
            "Type it on the confirmation page to finish setting up your account. It expires after a few minutes.\n\n" +
            "If you didn't make a StudyMyWay account, you can ignore this email.";

        public static string Reset(string userName, string code) =>
            $"Hi {userName},\n\n" +
            $"Your password reset code is:\n\n    {code}\n\n" +
            "Type it on the reset page along with your new password. It expires after a few minutes.\n\n" +
            "If you didn't ask to reset your password, you can ignore this email. Your password hasn't changed.";

        public static string PasswordChanged(string userName) =>
            $"Hi {userName},\n\n" +
            "Your StudyMyWay password was just changed.\n\n" +
            "If this was you, there's nothing else to do. If it wasn't, use \"Forgot your password?\" on the login page right away to set a new one.";
    }
}
