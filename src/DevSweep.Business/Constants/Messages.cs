// free signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Business.Constants;

/// <summary>Every message the user can see from the services, in Turkish. Methods fill in the details.</summary>
public static class Messages
{
    // Scans
    public const string ScanAlreadyRunning = "Bir tarama zaten sürüyor.";
    public const string ScanRequired = "Önce tarama yapılmalı.";
    public const string ScanCancelled = "Tarama iptal edildi.";
    public const string DiskScanAlreadyRunning = "Bir disk taraması zaten sürüyor.";
    public const string DiskScanRequired = "Önce disk taraması yapılmalı.";
    public const string DiskScanCancelled = "Disk taraması iptal edildi.";
    public const string ProjectNotFound = "Proje bulunamadı.";
    public const string UnknownItem = "Bilinmeyen öğe.";
    public const string ItemGone = "Klasör artık yok.";

    // Clean-up methods
    public static string UnknownMode(string mode) => $"Bilinmeyen yöntem: {mode}";
    public static string UnknownDeleteMode(string mode) => $"Bilinmeyen silme yöntemi: {mode}";

    // Operation titles
    public static string ArtifactsTitle(int projects) => $"Build temizliği · {projects} proje";
    public static string PackagesTitle(int versions) => $"NuGet · {versions} kullanılmayan sürüm";
    public static string FoldersTitle(string where, int files, string verb) => $"{where} · {files} dosya {verb}";
    public const string FolderLayout = "Klasör düzeni";
    public static string DiskTitle(int files, string verb) => $"Disk analizi · {files} dosya {verb}";
    public static string XcodeTitle(int items, string verb) => $"Xcode · {items} öğe {verb}";
    public const string VerbOrganised = "düzenlendi";
    public static string VerbTrashed => $"{RecycleBinName.To} taşındı";
    public const string VerbDeleted = "kalıcı silindi";
    public const string VerbQuarantined = "karantinaya alındı";

    // Items skipped in an operation
    public static string SkippedUnverified(string? path) => $"Atlandı (doğrulanamadı): {path}";
    public static string SkippedNotInFolder(string folder, string path) => $"Atlandı ({folder} klasöründe değil): {path}";
    public static string SkippedChanged(string path) => $"Atlandı (değişmiş ya da yok): {path}";
    public static string SkippedLockedOrChanged(string path) => $"Atlandı (kilitli ya da değişmiş): {path}";
    public static string SkippedInvalidSimulator(string name) => $"Atlandı (geçersiz simülatör): {name}";
    public static string SkippedInvalidRuntime(string name) => $"Atlandı (geçersiz sürüm): {name}";
    public static string SkippedUnknownKind(string name) => $"Atlandı (bilinmeyen tür): {name}";
    public static string NotFound(string path) => $"Bulunamadı: {path}";
    public static string CouldNotDelete(string why, string path) => $"Silinemedi ({why}): {path}";
    public static string SimctlFailed(string name, string why) => $"{name}: simctl hata verdi ({why})";
    public static string SimulatorLabel(string name) => $"Simülatör: {name}";

    // Xcode
    public const string XcodeDataMissing = "Xcode verisi yok; önce tarama yapılmalı.";
    public const string XcodeMacOnly = "Xcode temizliği yalnızca macOS'ta çalışır.";

    // History
    public const string OperationNotFound = "İşlem bulunamadı.";
    public const string OperationCannotBeUndone = "Bu işlem geri alınamaz.";
    public static string TrashCannotBeUndone => $"{RecycleBinName.To} taşınan dosyalar {RecycleBinName.Name} içinden geri yüklenir.";
    public const string DeletedCannotBeUndone = "Kalıcı silinen dosyalar geri alınamaz.";
    public static string OriginalPlaceTaken(string path) => $"Eski yer dolu, geri konmadı: {path}";

    // Settings and alerts
    public const string SmtpHostMissing = "SMTP sunucusu girilmedi.";
    public const string FromAddressMissing = "Gönderen adresi girilmedi.";
    public const string RecipientMissing = "Alıcı adresi girilmedi.";
    public const string InvalidMailAddress = "Gönderen ya da alıcı adresi geçerli bir e-posta adresi değil.";
    public static string MailFailed(string why) => $"E-posta gönderilemedi: {why}";

    // Bridge
    public const string PickFolderTitle = "Taranacak klasörü seç";
    public static string ParameterRequired(string name) => $"{name} gerekli";
    public static string UnknownMethod(string method) => $"Bilinmeyen metot: {method}";
    public static string Unexpected(string why) => $"Beklenmeyen hata: {why}";

    /// <summary>The Recycle Bin (Windows) or Trash (macOS), as the sentences above need it.</summary>
    private static class RecycleBinName
    {
        public static string Name => Core.Utilities.IO.RecycleBin.Name;
        public static string To => Core.Utilities.IO.RecycleBin.ToName;
    }
}
