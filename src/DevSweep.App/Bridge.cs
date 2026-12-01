// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using DevSweep.Host;
using Microsoft.Web.WebView2.Core;

namespace DevSweep.App;

/// <summary>
/// Windows side of the bridge: carries WebView2 messages to the shared <see cref="BridgeHost"/>
/// and gives it the native pieces it needs (folder picker, Explorer, window state).
/// </summary>
public sealed class Bridge : IHostShell, IDisposable
{
    private readonly CoreWebView2 _web;
    private readonly string _allowedOrigin;
    private readonly Dispatcher _dispatcher;
    private readonly Window _owner;
    private readonly BridgeHost _host;

    /// <summary>Raised when the theme setting changes, so the window can match its background.</summary>
    public event Action<string>? ThemeChanged;

    public Bridge(IServiceProvider services, CoreWebView2 web, string allowedOrigin, Dispatcher dispatcher, Window owner)
    {
        _web = web;
        _allowedOrigin = allowedOrigin;
        _dispatcher = dispatcher;
        _owner = owner;
        _host = new BridgeHost(services, this);
        _web.WebMessageReceived += OnMessage;
    }

    private async void OnMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!e.Source.StartsWith(_allowedOrigin, StringComparison.OrdinalIgnoreCase)) return;
        await _host.HandleAsync(e.WebMessageAsJson);
    }

    public string Platform => "windows";

    // Read from the timer thread; WindowState must be read on the UI thread.
    public bool IsMinimized => _dispatcher.Invoke(() => _owner.WindowState == WindowState.Minimized);

    public void PostJson(string json)
    {
        if (_dispatcher.CheckAccess()) _web.PostWebMessageAsJson(json);
        else _dispatcher.BeginInvoke(() => _web.PostWebMessageAsJson(json));
    }

    public Task<string?> PickFolderAsync(string title) =>
        _dispatcher.InvokeAsync(() =>
        {
            var dlg = new Microsoft.Win32.OpenFolderDialog { Title = title };
            return dlg.ShowDialog(_owner) == true ? dlg.FolderName : null;
        }).Task;

    public void Reveal(string path)
    {
        if (File.Exists(path)) Process.Start("explorer.exe", $"/select,\"{path}\"");
        else Process.Start("explorer.exe", $"\"{path}\"");
    }

    public void OnThemeChanged(string theme) => ThemeChanged?.Invoke(theme);

    public void Dispose() => _host.Dispose();
}
