// free signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Host;

/// <summary>What the bridge needs from the native window that hosts the web UI (WPF on Windows, Photino on macOS).</summary>
public interface IHostShell
{
    /// <summary>"windows" or "macos"; the UI uses it to show platform pages and wording.</summary>
    string Platform { get; }

    /// <summary>True while the window is minimised, so live load readings can pause.</summary>
    bool IsMinimized { get; }

    /// <summary>Sends one JSON message to the page. May be called from any thread.</summary>
    void PostJson(string json);

    /// <summary>Shows the native folder picker. Returns null when cancelled.</summary>
    Task<string?> PickFolderAsync(string title);

    /// <summary>Shows a file (selected) or a folder in Explorer or Finder.</summary>
    void Reveal(string path);

    /// <summary>The theme setting changed (light, dark or system).</summary>
    void OnThemeChanged(string theme);
}
