using Microsoft.JSInterop;
using System.Diagnostics;

namespace StudyMyWay.Components.Pages.Service
{
    public sealed class BrowserService
    {
        public bool OpenInChrome(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                return false;

            try
            {
                ProcessStartInfo psi;
                if (OperatingSystem.IsWindows())
                {
                    psi = new ProcessStartInfo("chrome", uri.AbsoluteUri) { UseShellExecute = true };
                }
                else if (OperatingSystem.IsMacOS())
                {
                    psi = new ProcessStartInfo("open");
                    psi.ArgumentList.Add("-a");
                    psi.ArgumentList.Add("Google Chrome");
                    psi.ArgumentList.Add(uri.AbsoluteUri);
                }
                else
                {
                    psi = new ProcessStartInfo("xdg-open");
                    psi.ArgumentList.Add(uri.AbsoluteUri);
                }

                Process.Start(psi);
                return true;
            }
            catch
            {
                // Chrome not found: fall back to the system default browser (Windows/macOS/Linux)
                try
                {
                    Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
                    return true;
                }
                catch { return false; }
            }
        }
    }
}
