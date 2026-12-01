using System.Runtime.InteropServices;

namespace DevSweep.Core.Utilities.IO;

/// <summary>
/// Sends files and folders to the Windows Recycle Bin or the macOS Trash through the system,
/// so they can be restored from there ("Put Back" on macOS).
/// </summary>
public static class RecycleBin
{
    /// <summary>What the bin is called on this system, for messages.</summary>
    public static string Name => OperatingSystem.IsMacOS() ? "Çöp Sepeti" : "Çöp Kutusu";

    /// <summary>The name with the "to" suffix: "Çöp Sepeti'ne" / "Çöp Kutusu'na".</summary>
    public static string ToName => OperatingSystem.IsMacOS() ? "Çöp Sepeti'ne" : "Çöp Kutusu'na";

    /// <summary>Moves one file or folder to the bin. Returns null on success, otherwise a message.</summary>
    public static string? Send(string path)
    {
        if (OperatingSystem.IsWindows()) return WindowsBin.Send(path);
        if (OperatingSystem.IsMacOS()) return MacTrash.Send(path);
        return $"Bu sistemde {Name} desteklenmiyor: {path}";
    }

    private static bool Gone(string path) => !File.Exists(path) && !Directory.Exists(path);

    private static class WindowsBin
    {
        private const uint FO_DELETE = 3;
        private const ushort FOF_SILENT = 0x0004;
        private const ushort FOF_NOCONFIRMATION = 0x0010;
        private const ushort FOF_ALLOWUNDO = 0x0040;
        private const ushort FOF_NOERRORUI = 0x0400;
        // Windows still asks before it deletes for good a file that does not fit in the bin.
        private const ushort FOF_WANTNUKEWARNING = 0x4000;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHFILEOPSTRUCTW
        {
            public IntPtr hwnd;
            public uint wFunc;
            public string pFrom;
            public string? pTo;
            public ushort fFlags;
            [MarshalAs(UnmanagedType.Bool)] public bool fAnyOperationsAborted;
            public IntPtr hNameMappings;
            public string? lpszProgressTitle;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SHQUERYRBINFO
        {
            public int cbSize;
            public long i64Size;
            public long i64NumItems;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHFileOperationW(ref SHFILEOPSTRUCTW op);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHQueryRecycleBinW(string rootPath, ref SHQUERYRBINFO info);

        private static bool IsAvailable(string path)
        {
            var root = Path.GetPathRoot(Path.GetFullPath(path));
            if (string.IsNullOrEmpty(root)) return false;
            var info = new SHQUERYRBINFO { cbSize = Marshal.SizeOf<SHQUERYRBINFO>() };
            return SHQueryRecycleBinW(root, ref info) == 0;
        }

        public static string? Send(string path)
        {
            if (!IsAvailable(path)) return $"Bu sürücüde Çöp Kutusu yok, atlandı: {path}";
            var op = new SHFILEOPSTRUCTW
            {
                wFunc = FO_DELETE,
                pFrom = Path.GetFullPath(path) + "\0\0",
                fFlags = FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_SILENT | FOF_NOERRORUI | FOF_WANTNUKEWARNING,
            };
            var rc = SHFileOperationW(ref op);
            if (op.fAnyOperationsAborted) return $"İptal edildi: {path}";
            if (rc != 0 || !Gone(path)) return $"Çöp Kutusuna taşınamadı (kod {rc}): {path}";
            return null;
        }
    }

    /// <summary>
    /// [NSFileManager trashItemAtURL:resultingItemURL:error:] through the Objective-C runtime: the same call
    /// Finder uses, so the item gets "Put Back" and no extra permission is needed.
    /// </summary>
    private static class MacTrash
    {
        private const string ObjC = "/usr/lib/libobjc.A.dylib";
        private static readonly Lazy<bool> FoundationLoaded = new(() =>
            NativeLibrary.TryLoad("/System/Library/Frameworks/Foundation.framework/Foundation", out _));

        public static string? Send(string path)
        {
            if (!FoundationLoaded.Value) return $"Foundation yüklenemedi, {ToName} taşınamadı: {path}";
            var pool = objc_autoreleasePoolPush();
            try
            {
                var str = MsgSendStr(objc_getClass("NSString"), sel_registerName("stringWithUTF8String:"), Path.GetFullPath(path));
                var url = MsgSend(objc_getClass("NSURL"), sel_registerName("fileURLWithPath:"), str);
                var fm = MsgSend(objc_getClass("NSFileManager"), sel_registerName("defaultManager"));
                var ok = MsgSendTrash(fm, sel_registerName("trashItemAtURL:resultingItemURL:error:"), url, IntPtr.Zero, out var error);
                if (ok != 0 && Gone(path)) return null;
                return $"{ToName} taşınamadı ({Describe(error)}): {path}";
            }
            finally
            {
                objc_autoreleasePoolPop(pool);
            }
        }

        private static string Describe(IntPtr error)
        {
            if (error == IntPtr.Zero) return "bilinmeyen hata";
            var text = MsgSend(error, sel_registerName("localizedDescription"));
            var utf8 = text == IntPtr.Zero ? IntPtr.Zero : MsgSend(text, sel_registerName("UTF8String"));
            return utf8 == IntPtr.Zero ? "bilinmeyen hata" : Marshal.PtrToStringUTF8(utf8) ?? "bilinmeyen hata";
        }

        [DllImport(ObjC)]
        private static extern IntPtr objc_getClass([MarshalAs(UnmanagedType.LPUTF8Str)] string name);

        [DllImport(ObjC)]
        private static extern IntPtr sel_registerName([MarshalAs(UnmanagedType.LPUTF8Str)] string name);

        [DllImport(ObjC)]
        private static extern IntPtr objc_autoreleasePoolPush();

        [DllImport(ObjC)]
        private static extern void objc_autoreleasePoolPop(IntPtr pool);

        [DllImport(ObjC, EntryPoint = "objc_msgSend")]
        private static extern IntPtr MsgSend(IntPtr receiver, IntPtr selector);

        [DllImport(ObjC, EntryPoint = "objc_msgSend")]
        private static extern IntPtr MsgSend(IntPtr receiver, IntPtr selector, IntPtr arg);

        [DllImport(ObjC, EntryPoint = "objc_msgSend")]
        private static extern IntPtr MsgSendStr(IntPtr receiver, IntPtr selector, [MarshalAs(UnmanagedType.LPUTF8Str)] string arg);

        [DllImport(ObjC, EntryPoint = "objc_msgSend")]
        private static extern byte MsgSendTrash(IntPtr receiver, IntPtr selector, IntPtr url, IntPtr resultingUrl, out IntPtr error);
    }
}
