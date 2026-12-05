using System.Net;
using System.Net.Http.Json;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace StudyMyWay.Components.Pages.Service
{
    // Email settings. There are two ways to send:
    //
    // 1. Brevo (used when deployed). Emails go out as an HTTPS request on port 443, which hosts like
    //    Render don't block. Set Email__BrevoApiKey and Email__FromEmail (an address you verified in Brevo).
    // 2. Gmail SMTP on port 587 (works on your computer; Render's free tier blocks it).
    //    Set Email:SmtpUser and Email:SmtpPassword in User Secrets.
    //
    // If a Brevo key is set, Brevo is used. Keys and passwords are secret: User Secrets on your
    // computer, environment variables on the host, never appsettings.json.
    public sealed class EmailSettings
    {
        public string Host { get; set; } = "smtp.gmail.com";
        public int Port { get; set; } = 587;
        public string FromName { get; set; } = "StudyMyWay";
        public string? SmtpUser { get; set; }
        public string? SmtpPassword { get; set; }

        public string? BrevoApiKey { get; set; }
        // The address emails come from. With Brevo it must be a sender you verified there.
        // If it's empty, SmtpUser is used.
        public string? FromEmail { get; set; }

        // How long to wait for the mail server before giving up. Pages wait for the email to be
        // sent, so without a limit a blocked connection (e.g. SMTP on Render's free tier)
        // would freeze the page for about 100 seconds.
        public int TimeoutSeconds { get; set; } = 15;

        public bool UsesBrevo => !string.IsNullOrWhiteSpace(BrevoApiKey);

        public bool IsConfigured => UsesBrevo
            ? !string.IsNullOrWhiteSpace(SenderEmail)
            : !string.IsNullOrWhiteSpace(SmtpUser) && !string.IsNullOrWhiteSpace(SmtpPassword);

        // The "from" address, without stray spaces.
        public string SenderEmail => string.IsNullOrWhiteSpace(FromEmail) ? CleanUser : FromEmail.Trim();

        // The address to log in with, without stray spaces.
        public string CleanUser => (SmtpUser ?? "").Trim();

        // Google shows App Passwords as "abcd efgh ijkl mnop", but the spaces aren't part of it,
        // so for Gmail they're removed. Other mail servers get the password exactly as written.
        public string CleanPassword =>
            Host.Trim().EndsWith("gmail.com", StringComparison.OrdinalIgnoreCase)
                ? new string((SmtpPassword ?? "").Where(c => !char.IsWhiteSpace(c)).ToArray())
                : SmtpPassword ?? "";
    }

    // Sends plain-text emails through Brevo's HTTPS API, or through SMTP (Gmail by default).
    // Until one of them is set up, nothing is sent: the email is written to the
    // log instead (Visual Studio's Output window / the console), so codes can be tested locally.
    public sealed class EmailSender
    {
        public const string BrevoUrl = "https://api.brevo.com/v3/smtp/email";

        // IOptionsMonitor (not IOptions) so edits to User Secrets are picked up without restarting the app.
        private readonly IOptionsMonitor<EmailSettings> _settings;
        private readonly IHttpClientFactory _http;
        private readonly ILogger<EmailSender> _log;

        public EmailSender(IOptionsMonitor<EmailSettings> settings, IHttpClientFactory http, ILogger<EmailSender> log)
        {
            _settings = settings;
            _http = http;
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

            return settings.UsesBrevo
                ? await SendWithBrevoAsync(settings, to, subject, body)
                : await SendWithSmtpAsync(settings, to, subject, body);
        }

        // Builds the request Brevo expects. Kept separate so it can be checked in the unit tests.
        public static HttpRequestMessage BuildBrevoRequest(EmailSettings settings, string to, string subject, string body)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, BrevoUrl)
            {
                Content = JsonContent.Create(new
                {
                    sender = new { name = settings.FromName, email = settings.SenderEmail },
                    to = new[] { new { email = to.Trim() } },
                    subject,
                    textContent = body,
                }),
            };
            request.Headers.Add("api-key", settings.BrevoApiKey!.Trim());
            request.Headers.Add("accept", "application/json");
            return request;
        }

        private async Task<bool> SendWithBrevoAsync(EmailSettings settings, string to, string subject, string body)
        {
            _log.LogInformation("Sending \"{Subject}\" to {To} from {From} through Brevo.", subject, to, settings.SenderEmail);
            try
            {
                using var request = BuildBrevoRequest(settings, to, subject, body);
                using var client = _http.CreateClient("Brevo");
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(settings.TimeoutSeconds));
                using var response = await client.SendAsync(request, timeout.Token);
                if (response.IsSuccessStatusCode)
                {
                    _log.LogInformation("Brevo accepted the email \"{Subject}\" to {To}. If it doesn't arrive, check that inbox's spam folder.",
                        subject, to);
                    return true;
                }

                // Brevo explains what went wrong, e.g. a wrong key or a sender that isn't verified.
                var reason = await response.Content.ReadAsStringAsync();
                _log.LogError("Brevo refused the email \"{Subject}\" to {To}: {Status} {Reason}",
                    subject, to, (int)response.StatusCode, reason);
                return false;
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Couldn't reach Brevo to send the email \"{Subject}\" to {To}.", subject, to);
                return false;
            }
        }

        private async Task<bool> SendWithSmtpAsync(EmailSettings settings, string to, string subject, string body)
        {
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
                // SmtpClient.Timeout only covers the old non-async Send, so the limit is a cancellation token.
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(settings.TimeoutSeconds));
                await smtp.SendMailAsync(message, timeout.Token);
                _log.LogInformation("Gmail accepted the email \"{Subject}\" to {To}. If it doesn't arrive, check that inbox's spam folder.",
                    subject, to);
                return true;
            }
            catch (Exception ex)
            {
                var why = ex is OperationCanceledException
                    ? $"{settings.Host}:{settings.Port} didn't answer within {settings.TimeoutSeconds} seconds. " +
                      "Many hosts (including Render's free tier) block SMTP; set Email__BrevoApiKey to send through Brevo instead."
                    : ex.Message;
                _log.LogError(ex, "Couldn't send the email \"{Subject}\" to {To}: {Why}", subject, to, why);
                return false;
            }
        }
    }

    // The words of each email, kept apart from the sending so they're easy to change and test.
    // Emails go out in the language of the page that sent them (the language the user picked).
    public static class AccountEmailText
    {
        private static string T(string english, params object?[] args) => SharedResource.Get(english, args);

        public static string ConfirmSubject => T("Your StudyMyWay confirmation code");
        public static string ResetSubject => T("Your StudyMyWay password reset code");
        public static string PasswordChangedSubject => T("Your StudyMyWay password was changed");

        public static string Confirm(string userName, string code) =>
            T("Hi {0},", userName) + "\n\n" +
            T("Welcome to StudyMyWay! Your confirmation code is:") + $"\n\n    {code}\n\n" +
            T("Type it on the confirmation page to finish setting up your account. It expires after a few minutes.") + "\n\n" +
            T("If you didn't make a StudyMyWay account, you can ignore this email.");

        public static string Reset(string userName, string code) =>
            T("Hi {0},", userName) + "\n\n" +
            T("Your password reset code is:") + $"\n\n    {code}\n\n" +
            T("Type it on the reset page along with your new password. It expires after a few minutes.") + "\n\n" +
            T("If you didn't ask to reset your password, you can ignore this email. Your password hasn't changed.");

        public static string PasswordChanged(string userName) =>
            T("Hi {0},", userName) + "\n\n" +
            T("Your StudyMyWay password was just changed.") + "\n\n" +
            T("If this was you, there's nothing else to do. If it wasn't, use \"Forgot your password?\" on the login page right away to set a new one.");
    }
}
