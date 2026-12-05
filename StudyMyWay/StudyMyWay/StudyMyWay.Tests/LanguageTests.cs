using System.ComponentModel.DataAnnotations;
using System.Globalization;
using StudyMyWay.Components.Model;
using StudyMyWay.Components.Pages.Service;

namespace StudyMyWay.Tests
{
    [TestClass]
    public sealed class LanguageTests
    {
        // Runs the check in one language, then puts the test thread back the way it was.
        private static T In<T>(string culture, Func<T> check)
        {
            var (ui, current) = (CultureInfo.CurrentUICulture, CultureInfo.CurrentCulture);
            try
            {
                CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = new CultureInfo(culture);
                return check();
            }
            finally
            {
                (CultureInfo.CurrentUICulture, CultureInfo.CurrentCulture) = (ui, current);
            }
        }

        [TestMethod]
        public void EnglishShowsTheTextAsWritten()
        {
            Assert.AreEqual("Log in", In("en", () => SharedResource.Get("Log in")));
        }

        [TestMethod]
        public void SpanishIsTranslated()
        {
            Assert.AreEqual("Iniciar sesión", In("es", () => SharedResource.Get("Log in")));
        }

        [TestMethod]
        public void BrazilianPortugueseIsTranslated()
        {
            Assert.AreEqual("Entrar", In("pt-BR", () => SharedResource.Get("Log in")));
        }

        [TestMethod]
        public void OtherSpanishCountriesGetSpanish()
        {
            Assert.AreEqual("Iniciar sesión", In("es-MX", () => SharedResource.Get("Log in")));
        }

        [TestMethod]
        public void TextWithoutATranslationStaysEnglish()
        {
            Assert.AreEqual("Not translated yet", In("es", () => SharedResource.Get("Not translated yet")));
        }

        [TestMethod]
        public void NumbersAreFilledIn()
        {
            Assert.AreEqual("Demasiados códigos incorrectos. Espera 15 minutos y envía un código nuevo.",
                In("es", () => SharedResource.Get("Too many wrong codes. Wait {0} minutes, then send a new code.", 15)));
        }

        [TestMethod]
        public void PickerOffersTheThreeLanguages()
        {
            CollectionAssert.AreEqual(new[] { "en", "es", "pt-BR" }, Languages.Codes);
        }

        [TestMethod]
        public void SpanishVariantsMatchSpanish()
        {
            Assert.AreEqual("es", Languages.Match("es-AR"));
            Assert.AreEqual("pt-BR", Languages.Match("pt-br"));
            Assert.IsNull(Languages.Match("fr"));
            Assert.IsNull(Languages.Match(null));
        }

        [TestMethod]
        public void FormMessagesAreTranslated()
        {
            var errors = In("pt-BR", () =>
            {
                var form = new RegisterForm();
                var results = new List<ValidationResult>();
                Validator.TryValidateObject(form, new ValidationContext(form), results, validateAllProperties: true);
                return results.Select(r => r.ErrorMessage).ToList();
            });
            CollectionAssert.Contains(errors, "Escolha um nome de usuário.");
        }

        [TestMethod]
        public void EmailsAreTranslated()
        {
            var body = In("es", () => AccountEmailText.Confirm("ana", "482913"));
            StringAssert.StartsWith(body, "Hola, ana:");
            StringAssert.Contains(body, "482913");
            Assert.AreEqual("Tu código de confirmación de StudyMyWay", In("es", () => AccountEmailText.ConfirmSubject));
        }

        [TestMethod]
        public void PasswordRulesAreTranslated()
        {
            var error = In("pt-BR", () => new LocalizedIdentityErrors().PasswordTooShort(8).Description);
            Assert.AreEqual("A senha deve ter pelo menos 8 caracteres.", error);
        }

        [TestMethod]
        public void MusicLinkErrorsAreTranslated()
        {
            var error = In("es", () => { MusicLink.Parse("lo-fi beats", out var e); return e; });
            StringAssert.StartsWith(error, "Eso no es un enlace web.");
        }

        [TestMethod]
        public void ChoicesPickedInCodeAreTranslated()
        {
            Assert.AreEqual("Azul-marinho", In("pt-BR", () => SharedResource.Get("Navy")));
            Assert.AreEqual("Descanso corto", In("es", () => SharedResource.Get("Short break")));
        }
    }
}
