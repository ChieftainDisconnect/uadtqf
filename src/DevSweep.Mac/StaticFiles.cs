// free signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Mac;

/// <summary>Serves the built UI from the app bundle for app://localhost/… requests.</summary>
internal static class StaticFiles
{
    private static readonly Dictionary<string, string> Types = new(StringComparer.OrdinalIgnoreCase)
    {
        [".html"] = "text/html",
        [".js"] = "text/javascript",
        [".mjs"] = "text/javascript",
        [".css"] = "text/css",
        [".json"] = "application/json",
        [".svg"] = "image/svg+xml",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".ico"] = "image/x-icon",
        [".woff"] = "font/woff",
        [".woff2"] = "font/woff2",
        [".ttf"] = "font/ttf",
        [".map"] = "application/json",
    };

    public static Stream Serve(string root, string url, out string contentType)
    {
        var rootFull = Path.GetFullPath(root) + Path.DirectorySeparatorChar;
        var relative = Uri.TryCreate(url, UriKind.Absolute, out var uri) ? Uri.UnescapeDataString(uri.AbsolutePath).TrimStart('/') : "";
        if (relative.Length == 0) relative = "index.html";
        var full = Path.GetFullPath(Path.Combine(rootFull, relative));

        // Never serve anything outside the UI folder; unknown paths get the app (single-page routing).
        if (!full.StartsWith(rootFull, StringComparison.Ordinal) || !File.Exists(full))
            full = Path.Combine(rootFull, "index.html");

        contentType = Types.TryGetValue(Path.GetExtension(full), out var t) ? t : "application/octet-stream";
        return File.OpenRead(full);
    }
}
