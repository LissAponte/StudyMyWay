using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace StudyMyWay.Desktop
{
    // The app's main window: the StudyMyWay website, exactly as it looks in a browser.
    // Anything the site opens in a new window (the Browser button) goes to the floating
    // BrowserWindow instead, which stays in front of every other window until you close it.
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            Loaded += async (_, _) => await StartAsync();
        }

        private async Task StartAsync()
        {
            try
            {
                await Site.EnsureCoreWebView2Async(await App.BrowserEngine);
                Site.CoreWebView2.NewWindowRequested += OnNewWindowRequested;
                Site.CoreWebView2.DocumentTitleChanged += (_, _) => Title = Site.CoreWebView2.DocumentTitle;
                Site.Source = App.SiteUrl;
            }
            catch (WebView2RuntimeNotFoundException)
            {
                ShowProblem("This app needs the Microsoft Edge WebView2 Runtime, which Windows 10 and 11 normally include. " +
                            "Install it from https://developer.microsoft.com/microsoft-edge/webview2/ and open the app again.");
            }
            catch (Exception ex)
            {
                ShowProblem("StudyMyWay couldn't start its browser engine: " + ex.Message);
            }
        }

        private void ShowProblem(string message)
        {
            Site.Visibility = Visibility.Collapsed;
            Problem.Text = message;
            Problem.Visibility = Visibility.Visible;
        }

        private async void OnNewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            // Already open: show the page there instead of opening a second pop-up.
            if (BrowserWindow.Current is { } open)
            {
                e.Handled = true;
                open.ShowPage(e.Uri);
                return;
            }

            // Hand the website's new window to a fresh pop-up, so window.open works as it does in a browser.
            var deferral = e.GetDeferral();
            try
            {
                var popup = new BrowserWindow(e.WindowFeatures);
                popup.Show();
                e.NewWindow = await popup.ReadyAsync();
                e.Handled = true;
            }
            catch (Exception)
            {
                e.Handled = false;   // let WebView2 open its own plain window rather than nothing
            }
            finally
            {
                deferral.Complete();
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            BrowserWindow.Current?.Close();
            base.OnClosed(e);
        }
    }
}
