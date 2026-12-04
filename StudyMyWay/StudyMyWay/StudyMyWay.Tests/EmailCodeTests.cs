using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Caching.Memory;
using StudyMyWay.Components.Model;
using StudyMyWay.Components.Pages.Service;
namespace StudyMyWay.Tests
{
    [TestClass]
    public sealed class EmailCodeTests
    {
        private static bool IsValid(object form) =>
            Validator.TryValidateObject(form, new ValidationContext(form), new List<ValidationResult>(), validateAllProperties: true);

        private static CodeGuard NewGuard() => new CodeGuard(new MemoryCache(new MemoryCacheOptions()));

        // ---------- Codes typed by the user ----------

        [TestMethod]
        public void SixDigitCodeIsValid()
        {
            Assert.IsTrue(IsValid(new CodeForm { Code = "482913" }));
        }

        [TestMethod]
        public void CodeWithSpaceInTheMiddleIsValid()
        {
            Assert.IsTrue(IsValid(new CodeForm { Code = "482 913" }));
        }

        [TestMethod]
        public void FiveDigitCodeIsNotValid()
        {
            Assert.IsFalse(IsValid(new CodeForm { Code = "48291" }));
        }

        [TestMethod]
        public void CodeWithLettersIsNotValid()
        {
            Assert.IsFalse(IsValid(new CodeForm { Code = "48291a" }));
        }

        [TestMethod]
        public void EmptyCodeIsNotValid()
        {
            Assert.IsFalse(IsValid(new CodeForm { Code = "" }));
        }

        [TestMethod]
        public void CleanCodeKeepsOnlyDigits()
        {
            Assert.AreEqual("482913", AccountRules.CleanCode(" 482 913 "));
        }

        [TestMethod]
        public void CleanCodeOfNothingIsEmpty()
        {
            Assert.AreEqual("", AccountRules.CleanCode(null));
        }

        // ---------- Forgot / reset password forms ----------

        [TestMethod]
        public void ForgotPasswordNeedsAnEmail()
        {
            Assert.IsFalse(IsValid(new EmailForm { Email = "" }));
        }

        [TestMethod]
        public void ForgotPasswordWithEmailIsValid()
        {
            Assert.IsTrue(IsValid(new EmailForm { Email = "alice@example.com" }));
        }

        [TestMethod]
        public void FilledInResetFormIsValid()
        {
            Assert.IsTrue(IsValid(new ResetPasswordForm { Code = "482913", Password = "Password1", ConfirmPassword = "Password1" }));
        }

        [TestMethod]
        public void NewPasswordsMustMatch()
        {
            Assert.IsFalse(IsValid(new ResetPasswordForm { Code = "482913", Password = "Password1", ConfirmPassword = "Password2" }));
        }

        [TestMethod]
        public void NewPasswordNeedsEightCharacters()
        {
            Assert.IsFalse(IsValid(new ResetPasswordForm { Code = "482913", Password = "Pass1", ConfirmPassword = "Pass1" }));
        }

        // ---------- Email wording ----------

        [TestMethod]
        public void ConfirmationEmailHasTheCodeAndName()
        {
            var text = AccountEmailText.Confirm("alice", "482913");
            StringAssert.Contains(text, "482913");
            StringAssert.Contains(text, "alice");
        }

        [TestMethod]
        public void ResetEmailHasTheCode()
        {
            StringAssert.Contains(AccountEmailText.Reset("alice", "482913"), "482913");
        }

        [TestMethod]
        public void PasswordChangedEmailSaysWhatToDo()
        {
            StringAssert.Contains(AccountEmailText.PasswordChanged("alice"), "Forgot your password?");
        }

        [TestMethod]
        public void EmailWithoutLoginIsNotSetUp()
        {
            Assert.IsFalse(new EmailSettings().IsConfigured);
        }

        [TestMethod]
        public void EmailWithLoginIsSetUp()
        {
            Assert.IsTrue(new EmailSettings { SmtpUser = "app@gmail.com", SmtpPassword = "abcd efgh ijkl mnop" }.IsConfigured);
        }

        [TestMethod]
        public void EmailDefaultsToGmail()
        {
            var settings = new EmailSettings();
            Assert.AreEqual("smtp.gmail.com", settings.Host);
            Assert.AreEqual(587, settings.Port);
        }

        [TestMethod]
        public void GmailAppPasswordSpacesAreRemoved()
        {
            var settings = new EmailSettings { SmtpUser = "app@gmail.com", SmtpPassword = "abcd efgh ijkl mnop" };
            Assert.AreEqual("abcdefghijklmnop", settings.CleanPassword);
        }

        [TestMethod]
        public void OtherMailServerPasswordIsKeptAsIs()
        {
            var settings = new EmailSettings { Host = "smtp.example.com", SmtpUser = "app@example.com", SmtpPassword = "pass word" };
            Assert.AreEqual("pass word", settings.CleanPassword);
        }

        [TestMethod]
        public void SpacesAroundSenderAreRemoved()
        {
            Assert.AreEqual("app@gmail.com", new EmailSettings { SmtpUser = "  app@gmail.com " }.CleanUser);
        }

        // ---------- Brevo ----------

        [TestMethod]
        public void BrevoKeyAndSenderIsSetUp()
        {
            var settings = new EmailSettings { BrevoApiKey = "xkeysib-test", FromEmail = "app@gmail.com" };
            Assert.IsTrue(settings.UsesBrevo);
            Assert.IsTrue(settings.IsConfigured);
        }

        [TestMethod]
        public void BrevoKeyWithoutSenderIsNotSetUp()
        {
            Assert.IsFalse(new EmailSettings { BrevoApiKey = "xkeysib-test" }.IsConfigured);
        }

        [TestMethod]
        public void BrevoSenderFallsBackToSmtpUser()
        {
            var settings = new EmailSettings { BrevoApiKey = "xkeysib-test", SmtpUser = " app@gmail.com " };
            Assert.IsTrue(settings.IsConfigured);
            Assert.AreEqual("app@gmail.com", settings.SenderEmail);
        }

        [TestMethod]
        public void GmailLoginAloneDoesNotUseBrevo()
        {
            Assert.IsFalse(new EmailSettings { SmtpUser = "app@gmail.com", SmtpPassword = "abcd efgh ijkl mnop" }.UsesBrevo);
        }

        [TestMethod]
        public async Task BrevoRequestHasKeySenderAndMessage()
        {
            var settings = new EmailSettings { BrevoApiKey = " xkeysib-test ", FromEmail = "app@gmail.com" };
            using var request = EmailSender.BuildBrevoRequest(settings, "student@example.com", "Your code", "Hi, 123456");

            Assert.AreEqual(HttpMethod.Post, request.Method);
            Assert.AreEqual(EmailSender.BrevoUrl, request.RequestUri!.ToString());
            Assert.AreEqual("xkeysib-test", request.Headers.GetValues("api-key").Single());

            using var json = System.Text.Json.JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
            var root = json.RootElement;
            Assert.AreEqual("app@gmail.com", root.GetProperty("sender").GetProperty("email").GetString());
            Assert.AreEqual("StudyMyWay", root.GetProperty("sender").GetProperty("name").GetString());
            Assert.AreEqual("student@example.com", root.GetProperty("to")[0].GetProperty("email").GetString());
            Assert.AreEqual("Your code", root.GetProperty("subject").GetString());
            Assert.AreEqual("Hi, 123456", root.GetProperty("textContent").GetString());
        }

        // ---------- Time limit ----------

        private sealed class FixedOptions<T>(T value) : Microsoft.Extensions.Options.IOptionsMonitor<T>
        {
            public T CurrentValue => value;
            public T Get(string? name) => value;
            public IDisposable? OnChange(Action<T, string?> listener) => null;
        }

        private sealed class PlainHttpClients : IHttpClientFactory
        {
            public HttpClient CreateClient(string name) => new HttpClient();
        }

        private static EmailSender NewSender(EmailSettings settings) =>
            new EmailSender(new FixedOptions<EmailSettings>(settings), new PlainHttpClients(),
                Microsoft.Extensions.Logging.Abstractions.NullLogger<EmailSender>.Instance);

        [TestMethod]
        public void EmailWaitsFifteenSecondsByDefault()
        {
            Assert.AreEqual(15, new EmailSettings().TimeoutSeconds);
        }

        [TestMethod]
        public async Task UnreachableMailServerGivesUpInsteadOfFreezing()
        {
            // 10.255.255.1 never answers, like Gmail's port on a host that blocks SMTP.
            var settings = new EmailSettings
            {
                Host = "10.255.255.1", SmtpUser = "app@example.com", SmtpPassword = "secret", TimeoutSeconds = 2,
            };
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var sent = await NewSender(settings).SendAsync("student@example.com", "Your code", "123456");

            Assert.IsFalse(sent);
            Assert.IsTrue(clock.Elapsed < TimeSpan.FromSeconds(10), $"Took {clock.Elapsed.TotalSeconds:0} seconds");
        }

        // ---------- Limits on codes ----------

        [TestMethod]
        public void FirstCodeCanBeSent()
        {
            Assert.IsTrue(NewGuard().TryStartSend("user1", "confirm"));
        }

        [TestMethod]
        public void SecondCodeRightAwayIsTooSoon()
        {
            var guard = NewGuard();
            guard.TryStartSend("user1", "confirm");
            Assert.IsFalse(guard.TryStartSend("user1", "confirm"));
        }

        [TestMethod]
        public void ResetCodeCanBeSentRightAfterConfirmCode()
        {
            var guard = NewGuard();
            guard.TryStartSend("user1", "confirm");
            Assert.IsTrue(guard.TryStartSend("user1", "reset"));
        }

        [TestMethod]
        public void OtherUsersAreNotSlowedDown()
        {
            var guard = NewGuard();
            guard.TryStartSend("user1", "confirm");
            Assert.IsTrue(guard.TryStartSend("user2", "confirm"));
        }

        [TestMethod]
        public void FourWrongCodesStillAllowed()
        {
            var guard = NewGuard();
            for (var i = 0; i < CodeGuard.MaxWrongCodes - 1; i++) guard.RecordWrong("user1", "reset");
            Assert.IsFalse(guard.TooManyWrong("user1", "reset"));
        }

        [TestMethod]
        public void FiveWrongCodesAreTooMany()
        {
            var guard = NewGuard();
            for (var i = 0; i < CodeGuard.MaxWrongCodes; i++) guard.RecordWrong("user1", "reset");
            Assert.IsTrue(guard.TooManyWrong("user1", "reset"));
        }

        [TestMethod]
        public void RightCodeClearsWrongTries()
        {
            var guard = NewGuard();
            for (var i = 0; i < CodeGuard.MaxWrongCodes; i++) guard.RecordWrong("user1", "reset");
            guard.Clear("user1", "reset");
            Assert.IsFalse(guard.TooManyWrong("user1", "reset"));
        }

        [TestMethod]
        public void WrongResetCodesDontBlockConfirming()
        {
            var guard = NewGuard();
            for (var i = 0; i < CodeGuard.MaxWrongCodes; i++) guard.RecordWrong("user1", "reset");
            Assert.IsFalse(guard.TooManyWrong("user1", "confirm"));
        }
    }
}
