// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;

namespace DevSweep.Infrastructure.Security;

/// <summary>Picks the secret store for this operating system. The secret is the SMTP password.</summary>
public static class SecretStoreFactory
{
    /// <summary>Windows: encrypted for this user with DPAPI. macOS: the login Keychain.</summary>
    public static ISecretStore Create(string secretFile) =>
        OperatingSystem.IsWindows() ? new DpapiSecretStore(secretFile)
        : OperatingSystem.IsMacOS() ? new KeychainSecretStore()
        : new MemorySecretStore();
}

/// <summary>Holds the secret for this run only; used where the system has no store we support.</summary>
public sealed class MemorySecretStore : ISecretStore
{
    private string? _value;
    public string? Get() => _value;
    public void Set(string? value) => _value = string.IsNullOrEmpty(value) ? null : value;
}

/// <summary>A file only this Windows user can decrypt (DPAPI, CurrentUser scope).</summary>
[SupportedOSPlatform("windows")]
internal sealed class DpapiSecretStore(string path) : ISecretStore
{
    // Extra entropy so another program running as the same user cannot decrypt it by accident.
    private static readonly byte[] Entropy = "Clearo.SmtpPassword.v1"u8.ToArray();

    public string? Get()
    {
        try
        {
            if (!File.Exists(path)) return null;
            var plain = ProtectedData.Unprotect(File.ReadAllBytes(path), Entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(plain);
        }
        catch (Exception ex) when (ex is CryptographicException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public void Set(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            if (File.Exists(path)) File.Delete(path);
            return;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var cipher = ProtectedData.Protect(Encoding.UTF8.GetBytes(value), Entropy, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(path, cipher);
    }
}

/// <summary>A generic password item in the user's login Keychain.</summary>
[SupportedOSPlatform("macos")]
internal sealed class KeychainSecretStore : ISecretStore
{
    private const string SecurityLib = "/System/Library/Frameworks/Security.framework/Security";
    private const string CoreFoundationLib = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const int ErrSecItemNotFound = -25300;

    private static readonly byte[] Service = "Clearo SMTP"u8.ToArray();
    private static readonly byte[] Account = "smtp-password"u8.ToArray();

    [DllImport(SecurityLib)]
    private static extern int SecKeychainFindGenericPassword(IntPtr keychainOrArray, uint serviceNameLength, byte[] serviceName,
        uint accountNameLength, byte[] accountName, out uint passwordLength, out IntPtr passwordData, out IntPtr itemRef);

    [DllImport(SecurityLib)]
    private static extern int SecKeychainAddGenericPassword(IntPtr keychain, uint serviceNameLength, byte[] serviceName,
        uint accountNameLength, byte[] accountName, uint passwordLength, byte[] passwordData, IntPtr itemRef);

    [DllImport(SecurityLib)]
    private static extern int SecKeychainItemModifyAttributesAndData(IntPtr itemRef, IntPtr attrList, uint length, byte[] data);

    [DllImport(SecurityLib)]
    private static extern int SecKeychainItemDelete(IntPtr itemRef);

    [DllImport(SecurityLib)]
    private static extern int SecKeychainItemFreeContent(IntPtr attrList, IntPtr data);

    [DllImport(CoreFoundationLib)]
    private static extern void CFRelease(IntPtr cf);

    public string? Get()
    {
        var status = SecKeychainFindGenericPassword(IntPtr.Zero, (uint)Service.Length, Service, (uint)Account.Length, Account,
            out var length, out var data, out var item);
        if (status != 0) return null;
        try
        {
            var bytes = new byte[length];
            Marshal.Copy(data, bytes, 0, (int)length);
            return Encoding.UTF8.GetString(bytes);
        }
        finally
        {
            SecKeychainItemFreeContent(IntPtr.Zero, data);
            if (item != IntPtr.Zero) CFRelease(item);
        }
    }

    public void Set(string? value)
    {
        var status = SecKeychainFindGenericPassword(IntPtr.Zero, (uint)Service.Length, Service, (uint)Account.Length, Account,
            out _, out var data, out var item);
        if (status == 0) SecKeychainItemFreeContent(IntPtr.Zero, data);
        else if (status != ErrSecItemNotFound) throw new InvalidOperationException($"Anahtar Zinciri okunamadı (kod {status}).");

        try
        {
            if (string.IsNullOrEmpty(value))
            {
                if (item != IntPtr.Zero) SecKeychainItemDelete(item);
                return;
            }
            var secret = Encoding.UTF8.GetBytes(value);
            status = item != IntPtr.Zero
                ? SecKeychainItemModifyAttributesAndData(item, IntPtr.Zero, (uint)secret.Length, secret)
                : SecKeychainAddGenericPassword(IntPtr.Zero, (uint)Service.Length, Service, (uint)Account.Length, Account,
                    (uint)secret.Length, secret, IntPtr.Zero);
            if (status != 0) throw new InvalidOperationException($"Parola Anahtar Zinciri'ne kaydedilemedi (kod {status}).");
        }
        finally
        {
            if (item != IntPtr.Zero) CFRelease(item);
        }
    }
}
