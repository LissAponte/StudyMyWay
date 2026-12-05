using System.Globalization;
using System.Resources;

namespace StudyMyWay
{
    // The app's text is written in English right in the pages, e.g. @L["Log in"].
    // The English text is also the key: Resources/SharedResource.es.resx and
    // Resources/SharedResource.pt-BR.resx hold the Spanish and Brazilian Portuguese for each one.
    // A text with no translation yet shows in English, so a missing entry never breaks a page.
    //
    // To add or change a translation, open the .resx file in Visual Studio: Name is the English text,
    // Value is the translation. Text with {0}, {1}... keeps those markers in the translation.
    public sealed class SharedResource
    {
        private static readonly ResourceManager Resources =
            new("StudyMyWay.Resources.SharedResource", typeof(SharedResource).Assembly);

        // For code that can't use @inject IStringLocalizer (validation messages, emails, static helpers).
        // Uses the language of the current page or request.
        public static string Get(string english) =>
            Resources.GetString(english, CultureInfo.CurrentUICulture) ?? english;

        public static string Get(string english, params object?[] args) =>
            string.Format(CultureInfo.CurrentCulture, Get(english), args);
    }

    // The languages a user can pick. The choice is kept in a cookie (see Program.cs, /language).
    public static class Languages
    {
        public const string Default = "en";

        // Code → the language's name, written in that language so anyone can find their own.
        public static readonly IReadOnlyList<(string Code, string Name)> All =
        [
            ("en", "English"),
            ("es", "Español"),
            ("pt-BR", "Português (Brasil)"),
        ];

        public static string[] Codes => All.Select(l => l.Code).ToArray();

        // The supported language for a culture such as "es-MX" or "pt-BR", or null if there's none.
        public static string? Match(string? culture)
        {
            if (string.IsNullOrWhiteSpace(culture)) return null;
            var exact = All.FirstOrDefault(l => string.Equals(l.Code, culture, StringComparison.OrdinalIgnoreCase)).Code;
            if (exact is not null) return exact;
            // Other Spanish variants (es-MX, es-ES...) get Spanish. Only Brazilian Portuguese is offered.
            return culture.StartsWith("es", StringComparison.OrdinalIgnoreCase) ? "es" : null;
        }

        // The current page's language, as one of the codes above.
        public static string Current => Match(CultureInfo.CurrentUICulture.Name) ?? Default;
    }
}
