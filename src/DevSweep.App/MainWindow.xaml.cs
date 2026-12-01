// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace DevSweep.App;

public partial class MainWindow : Window
{
    private const string AppHost = "app.devsweep";
    private Bridge? _bridge;

    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => ApplyTheme(App.Settings.Current.Theme);
        // Some Windows builds ignore the title bar mode until the window is on screen.
        ContentRendered += (_, _) => ApplyTheme(App.Settings.Current.Theme);
        Loaded += async (_, _) => await InitAsync();
    }

    /// <summary>Matches the window frame and background to the app theme, so there is no white flash.</summary>
    private bool _starting = true;

    private void ApplyTheme(string theme)
    {
        var dark = theme == "dark" || (theme == "system" && WindowsUsesDarkApps());
        // Until the page has loaded, the background matches the always-dark start-up screen.
        var color = _starting ? Color.FromRgb(0x0B, 0x0B, 0x10)
            : dark ? Color.FromRgb(0x0E, 0x0E, 0x13) : Color.FromRgb(0xF1, 0xF4, 0xF7);
        Background = new SolidColorBrush(color);
        Status.Foreground = new SolidColorBrush(dark || _starting ? Color.FromRgb(0x7D, 0x78, 0x96) : Color.FromRgb(0x10, 0x10, 0x14));
        Web.DefaultBackgroundColor = System.Drawing.Color.FromArgb(color.R, color.G, color.B);
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
        {
            var on = dark ? 1 : 0;
            if (DwmSetWindowAttribute(hwnd, 20 /* DWMWA_USE_IMMERSIVE_DARK_MODE */, ref on, sizeof(int)) != 0)
                _ = DwmSetWindowAttribute(hwnd, 19 /* same attribute before Windows 10 20H1 */, ref on, sizeof(int));
            // Ask Windows to redraw the frame so the new title bar colour shows at once.
            SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
        }
    }

    private static bool WindowsUsesDarkApps()
    {
        using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    private const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_NOZORDER = 0x0004, SWP_NOACTIVATE = 0x0010, SWP_FRAMECHANGED = 0x0020;

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);

    private async Task InitAsync()
    {
        try
        {
            var env = await CoreWebView2Environment.CreateAsync(userDataFolder: Path.Combine(App.Options.DataDir, "WebView2"));
            await Web.EnsureCoreWebView2Async(env);
        }
        catch (WebView2RuntimeNotFoundException)
        {
            Status.Text = "WebView2 Runtime bulunamadı. https://go.microsoft.com/fwlink/p/?LinkId=2124703 adresinden kurabilirsin.";
            return;
        }

        var core = Web.CoreWebView2;
#if !DEBUG
        core.Settings.AreDevToolsEnabled = false;
        core.Settings.AreDefaultContextMenusEnabled = false;
#endif
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.AreBrowserAcceleratorKeysEnabled = false;

        var devUrl = Environment.GetEnvironmentVariable("DEVSWEEP_DEV_URL");
        var startUrl = string.IsNullOrWhiteSpace(devUrl) ? $"https://{AppHost}/index.html" : devUrl.Trim();
        var allowedOrigin = new Uri(startUrl).GetLeftPart(UriPartial.Authority);

        if (string.IsNullOrWhiteSpace(devUrl))
        {
            var root = Path.Combine(AppContext.BaseDirectory, "wwwroot");
            if (!File.Exists(Path.Combine(root, "index.html")))
            {
                Status.Text = "Arayüz dosyaları bulunamadı (wwwroot). ui klasöründe 'npm run build' çalıştır.";
                return;
            }
            core.SetVirtualHostNameToFolderMapping(AppHost, root, CoreWebView2HostResourceAccessKind.DenyCors);
        }

        // Keep the app inside its own origin: external links open in the default browser.
        core.NewWindowRequested += (_, e) => { e.Handled = true; OpenExternal(e.Uri); };
        core.NavigationStarting += (_, e) =>
        {
            if (!e.Uri.StartsWith(allowedOrigin, StringComparison.OrdinalIgnoreCase)) { e.Cancel = true; OpenExternal(e.Uri); }
        };

        _bridge = new Bridge(App.Services, core, allowedOrigin, Dispatcher, this);
        _bridge.ThemeChanged += theme => Dispatcher.BeginInvoke(() => ApplyTheme(theme));
        core.NavigationCompleted += (_, _) =>
        {
            Status.Visibility = Visibility.Collapsed;
            _starting = false;
            ApplyTheme(App.Settings.Current.Theme);
        };
        core.Navigate(startUrl);
    }

    private static void OpenExternal(string uri)
    {
        if (Uri.TryCreate(uri, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp))
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(u.ToString()) { UseShellExecute = true });
    }
}
