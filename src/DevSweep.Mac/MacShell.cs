// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
using System.Diagnostics;
using DevSweep.Host;
using Photino.NET;

namespace DevSweep.Mac;

/// <summary>macOS side of the bridge: the Photino window, the folder picker and Finder.</summary>
internal sealed class MacShell(PhotinoWindow window) : IHostShell
{
    private volatile bool _pageReady;

    public string Platform => "macos";

    // Live readings are cheap; they keep going while the window is in the Dock.
    public bool IsMinimized => false;

    /// <summary>Called when the page sends its first message; nothing is posted before it can listen.</summary>
    public void MarkPageReady() => _pageReady = true;

    public void PostJson(string json)
    {
        if (!_pageReady) return;
        // Photino hands the message to the main thread itself.
        window.SendWebMessage(json);
    }

    public Task<string?> PickFolderAsync(string title) =>
        Task.Run(() =>
        {
            string? picked = null;
            window.Invoke(() => picked = window.ShowOpenFolder(title, null, false)?.FirstOrDefault());
            return string.IsNullOrWhiteSpace(picked) ? null : picked;
        });

    public void Reveal(string path)
    {
        // "open -R" selects a file in Finder; a folder is opened.
        var args = File.Exists(path) ? new[] { "-R", path } : [path];
        using var _ = Process.Start(new ProcessStartInfo("/usr/bin/open", args) { UseShellExecute = false });
    }

    // The window frame follows the system appearance; the page draws its own theme.
    public void OnThemeChanged(string theme) { }
}
