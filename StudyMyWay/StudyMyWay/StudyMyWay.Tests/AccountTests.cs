using System.ComponentModel.DataAnnotations;
using StudyMyWay.Components.Model;
namespace StudyMyWay.Tests
{
    [TestClass]
    public sealed class AccountTests
    {
        private static bool IsValid(object form) =>
            Validator.TryValidateObject(form, new ValidationContext(form), new List<ValidationResult>(), validateAllProperties: true);

        private static RegisterForm GoodForm() => new RegisterForm
        {
            UserName = "alice",
            Email = "alice@example.com",
            Password = "Password1",
            ConfirmPassword = "Password1",
        };

        [TestMethod]
        public void FilledInRegisterFormIsValid()
        {
            Assert.IsTrue(IsValid(GoodForm()));
        }

        [TestMethod]
        public void UsernameIsRequired()
        {
            var form = GoodForm();
            form.UserName = "";
            Assert.IsFalse(IsValid(form));
        }

        [TestMethod]
        public void UsernameCannotBeTooShort()
        {
            var form = GoodForm();
            form.UserName = "al";
            Assert.IsFalse(IsValid(form));
        }

        [TestMethod]
        public void UsernameCannotBe31Characters()
        {
            var form = GoodForm();
            form.UserName = new string('a', 31);
            Assert.IsFalse(IsValid(form));
        }

        [TestMethod]
        public void UsernameCannotHaveSpaces()
        {
            var form = GoodForm();
            form.UserName = "alice smith";
            Assert.IsFalse(IsValid(form));
        }

        [TestMethod]
        public void EmailMustLookLikeAnEmail()
        {
            var form = GoodForm();
            form.Email = "alice.example.com";
            Assert.IsFalse(IsValid(form));
        }

        [TestMethod]
        public void PasswordNeedsEightCharacters()
        {
            var form = GoodForm();
            form.Password = form.ConfirmPassword = "Pass1";
            Assert.IsFalse(IsValid(form));
        }

        [TestMethod]
        public void PasswordsMustMatch()
        {
            var form = GoodForm();
            form.ConfirmPassword = "Password2";
            Assert.IsFalse(IsValid(form));
        }

        [TestMethod]
        public void LoginNeedsAPassword()
        {
            var form = new LoginForm { UserNameOrEmail = "alice", Password = "" };
            Assert.IsFalse(IsValid(form));
        }

        [TestMethod]
        public void LoginGoesBackToTheRequestedPage()
        {
            Assert.AreEqual("/note-dashboard", AccountRules.SafeReturnUrl("/note-dashboard"));
        }

        [TestMethod]
        public void LoginWithoutReturnPageGoesToWelcome()
        {
            Assert.AreEqual("initial-login", AccountRules.SafeReturnUrl(null));
        }

        [TestMethod]
        public void LoginNeverSendsYouToAnotherSite()
        {
            Assert.AreEqual("initial-login", AccountRules.SafeReturnUrl("https://evil.example"));
        }

        [TestMethod]
        public void LoginBlocksProtocolRelativeLinks()
        {
            Assert.AreEqual("initial-login", AccountRules.SafeReturnUrl("//evil.example"));
        }

        [TestMethod]
        public void UsernameCanHaveDotsDashesAndUnderscores()
        {
            var form = GoodForm();
            form.UserName = "alice.b-c_d";
            Assert.IsTrue(IsValid(form));
        }

        [TestMethod]
        public void ThreeLetterUsernameIsValid()
        {
            var form = GoodForm();
            form.UserName = "abc";
            Assert.IsTrue(IsValid(form));
        }

        [TestMethod]
        public void UsernameCanBe30Characters()
        {
            var form = GoodForm();
            form.UserName = new string('a', 30);
            Assert.IsTrue(IsValid(form));
        }

        [TestMethod]
        public void EmailIsRequired()
        {
            var form = GoodForm();
            form.Email = "";
            Assert.IsFalse(IsValid(form));
        }

        [TestMethod]
        public void PasswordCannotBe101Characters()
        {
            var form = GoodForm();
            form.Password = form.ConfirmPassword = new string('a', 100) + "B";
            Assert.IsFalse(IsValid(form));
        }

        [TestMethod]
        public void FilledInLoginFormIsValid()
        {
            Assert.IsTrue(IsValid(new LoginForm { UserNameOrEmail = "alice", Password = "Password1" }));
        }

        [TestMethod]
        public void LoginNeedsAUsername()
        {
            Assert.IsFalse(IsValid(new LoginForm { UserNameOrEmail = "", Password = "Password1" }));
        }

        [TestMethod]
        public void ReturnPageIsTrimmed()
        {
            Assert.AreEqual("/timer-dashboard", AccountRules.SafeReturnUrl("  /timer-dashboard  "));
        }

        [TestMethod]
        public void ReturnPageWithoutSlashIsNotUsed()
        {
            Assert.AreEqual("initial-login", AccountRules.SafeReturnUrl("note-dashboard"));
        }

        [TestMethod]
        public void BackslashTrickIsBlocked()
        {
            Assert.AreEqual("initial-login", AccountRules.SafeReturnUrl("/\\evil.example"));
        }

        [TestMethod]
        public void LoginCanUseAnotherFallbackPage()
        {
            Assert.AreEqual("/", AccountRules.SafeReturnUrl("", fallback: "/"));
        }
    }
}
