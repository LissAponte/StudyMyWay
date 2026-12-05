using System.IO;
using System.Text.Json;
using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace StudyMyWay.Desktop
{
    public partial class App : Application
    {
        private static Task<CoreWebView2Environment>? _browserEngine;

        // One shared browser engine for every window, so the pop-up shares the app's sign-in
        // and so the website's window.open can hand its new window to the pop-up.
        // Its data (cookies, saved logins) lives in %LOCALAPPDATA%\StudyMyWay\WebView2.
        public static Task<CoreWebView2Environment> BrowserEngine => _browserEngine ??=
            CoreWebView2Environment.CreateAsync(userDataFolder: Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StudyMyWay", "WebView2"));

        // The site to open: a command-line address first (StudyMyWay.Desktop.exe https://...),
        // then "SiteUrl" in desktopsettings.json, then the website running on this PC.
        public static Uri SiteUrl { get; private set; } = new("http://localhost:5153");

        protected override void OnStartup(StartupEventArgs e)
        {
            var address = e.Args.FirstOrDefault() ?? ReadSiteUrlSetting();
            if (Uri.TryCreate(address, UriKind.Absolute, out var url) && (url.Scheme == "https" || url.Scheme == "http"))
                SiteUrl = url;
            base.OnStartup(e);
        }

        private static string? ReadSiteUrlSetting()
        {
            try
            {
                var file = Path.Combine(AppContext.BaseDirectory, "desktopsettings.json");
                using var json = JsonDocument.Parse(File.ReadAllText(file));
                return json.RootElement.GetProperty("SiteUrl").GetString();
            }
            catch (Exception)
            {
                return null;   // missing or broken file: use the default
            }
        }
    }
}
