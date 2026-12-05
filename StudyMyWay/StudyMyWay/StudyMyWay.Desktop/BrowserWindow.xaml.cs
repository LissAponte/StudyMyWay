using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace StudyMyWay.Desktop
{
    // The floating browser opened by the website's Browser button. It's a real window, so every site
    // loads in it (LinkedIn included), and Topmost keeps it in front until its ✕ is clicked.
    // Only one is open at a time.
    public partial class BrowserWindow : Window
    {
        public static BrowserWindow? Current { get; private set; }

        private readonly TaskCompletionSource<CoreWebView2> _ready = new();

        public BrowserWindow(CoreWebView2WindowFeatures? features = null)
        {
            InitializeComponent();
            Current = this;

            // Use the size the website asked for (window.open's width/height), plus room for the toolbar.
            if (features is { HasSize: true })
            {
                Width = Math.Max(MinWidth, features.Width + 16);
                Height = Math.Max(MinHeight, features.Height + 80);
            }

            Loaded += async (_, _) => await StartAsync();
        }

        // Finishes once the page inside is ready to be handed to the website's window.open.
        public Task<CoreWebView2> ReadyAsync() => _ready.Task;

        private async Task StartAsync()
        {
            try
            {
                await Page.EnsureCoreWebView2Async(await App.BrowserEngine);
                var core = Page.CoreWebView2;
                core.NewWindowRequested += (_, e) => { e.Handled = true; core.Navigate(e.Uri); };   // links that open a new window stay in here
                core.DocumentTitleChanged += (_, _) => Title = core.DocumentTitle;
                core.SourceChanged += (_, _) => Address.Text = core.Source;
                core.HistoryChanged += (_, _) => UpdateButtons();
                core.NavigationStarting += (_, _) => BringBack();   // the Browser button was clicked again
                UpdateButtons();
                _ready.TrySetResult(core);
            }
            catch (Exception ex)
            {
                _ready.TrySetException(ex);
                Close();
            }
        }

        public void ShowPage(string url)
        {
            if (Page.CoreWebView2 is { } core) core.Navigate(url);
            BringBack();
        }

        private void BringBack()
        {
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
        }

        private void UpdateButtons()
        {
            BackButton.IsEnabled = Page.CanGoBack;
            ForwardButton.IsEnabled = Page.CanGoForward;
        }

        private void Back_Click(object sender, RoutedEventArgs e) { if (Page.CanGoBack) Page.GoBack(); }
        private void Forward_Click(object sender, RoutedEventArgs e) { if (Page.CanGoForward) Page.GoForward(); }
        private void Reload_Click(object sender, RoutedEventArgs e) => Page.Reload();

        protected override void OnClosed(EventArgs e)
        {
            if (Current == this) Current = null;
            Page.Dispose();
            base.OnClosed(e);
        }
    }
}
