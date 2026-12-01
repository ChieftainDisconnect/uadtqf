// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Business.Utilities.Scanning;

/// <summary>Reports the size of other developer caches. Read-only in this version.</summary>
public static class CacheScanner
{
    public static IReadOnlyList<CacheInfo> Scan(CancellationToken ct)
    {
        var candidates = Candidates();
        var result = new CacheInfo[candidates.Length];
        Parallel.For(0, candidates.Length, new ParallelOptions { CancellationToken = ct }, i =>
        {
            var (key, label, path) = candidates[i];
            var exists = Directory.Exists(path);
            result[i] = new CacheInfo(key, label, PathUtil.Normalize(path), exists, exists ? PathUtil.DirectorySize(path, ct) : 0);
        });
        return result;
    }

    private static (string Key, string Label, string Path)[] Candidates()
    {
        var home = PathUtil.Home;
        if (OperatingSystem.IsMacOS())
        {
            var caches = Path.Combine(home, "Library", "Caches");
            return
            [
                ("npm", "npm", Path.Combine(home, ".npm")),
                ("pub", "pub (Flutter)", Path.Combine(home, ".pub-cache")),
                ("gradle", "Gradle", Path.Combine(home, ".gradle", "caches")),
                ("cocoapods", "CocoaPods", Path.Combine(caches, "CocoaPods")),
                ("swiftpm", "Swift Package Manager", Path.Combine(caches, "org.swift.swiftpm")),
                ("homebrew", "Homebrew", Path.Combine(caches, "Homebrew")),
                ("temp", "Temp", Path.GetTempPath()),
            ];
        }
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return
        [
            ("npm", "npm", Path.Combine(local, "npm-cache")),
            ("pub", "pub (Flutter)", Path.Combine(local, "Pub", "Cache")),
            ("gradle", "Gradle", Path.Combine(home, ".gradle", "caches")),
            ("temp", "Temp", Path.GetTempPath()),
        ];
    }
}
