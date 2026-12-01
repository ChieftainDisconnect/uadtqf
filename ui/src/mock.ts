// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
// Sample data so the UI can be developed in a plain browser (npm run dev) without the .NET host.
import type {AlertSettings, AlertStatus, AppSettings, AppStateSnapshot, SystemMetrics, DiskCategory, DiskEntry, DiskReport, DriveSummary, Operation, Platform, ProjectFinding, ScanResult, XcodeGroup, XcodeItem, XcodeReport} from './types';

const GB = 1024 ** 3;
const MB = 1024 ** 2;

function project(name: string, kinds: string[], age: number, status: ProjectFinding['status'], artifacts: [string, number][], source: ProjectFinding['activitySource'] = 'commit'): ProjectFinding {
  const root = `D:\\Projects\\${name}`;
  const arts = artifacts.map(([n, b], i) => ({id: `a_${name}_${i}`, name: n, path: `${root}\\${n}`, projectPath: root, bytes: b}));
  return {
    id: `p_${name}`, name, rootPath: root, kinds, projectCount: 1,
    lastActivity: new Date(Date.now() - age * 86_400_000).toISOString(), activitySource: source, lastBuild: null, ageDays: age, status, hasGit: true,
    artifacts: arts, totalBytes: arts.reduce((s, a) => s + a.bytes, 0), defaultSelected: status === 'stale' && !settings.protectedPaths.includes(root), isProtected: settings.protectedPaths.includes(root),
  };
}

let settings: AppSettings = {
  scanRoots: ['D:\\Projects'], excludedPaths: [], staleDays: 30, nuGetKeepLatest: true,
  nuGetRecentDays: 14, quarantineDays: 7, desktopRecentDays: 7, archiveAgeDays: 30, oldDownloadDays: 90,
  protectedPaths: [], theme: 'system',
  alerts: {
    enabled: false, cpuEnabled: true, cpuThreshold: 90, ramEnabled: true, ramThreshold: 90, sustainSeconds: 60, cooldownMinutes: 30,
    smtpHost: '', smtpPort: 587, smtpSecurity: 'auto', smtpUser: '', fromAddress: '', fromName: 'Clearo', toAddress: '',
  },
};

let alertStatus: AlertStatus = {hasPassword: false, lastSentAt: null, lastSubject: null, lastError: null, lastErrorAt: null};

// The macOS preview (?platform=macos) shows a single start-up disk like a real Mac.
const drives: DriveSummary[] = new URLSearchParams(location.search).get('platform') === 'macos'
  ? [{name: 'Macintosh HD', label: '', isSystem: true, totalBytes: 994 * GB, freeBytes: 312 * GB}]
  : [
      {name: 'C:\\', label: '', isSystem: true, totalBytes: 512 * GB, freeBytes: 81 * GB},
      {name: 'D:\\', label: 'Veri', isSystem: false, totalBytes: 1024 * GB, freeBytes: 410 * GB},
    ];

function sampleScan(): ScanResult {
  const projects = [
    project('InvoiceApi', ['dotnet'], 142, 'stale', [['bin', 2.1 * GB], ['obj', 1.3 * GB]]),
    project('ShopFrontend', ['node'], 96, 'stale', [['node_modules', 2.4 * GB], ['dist', 0.3 * GB], ['.angular', 0.1 * GB]]),
    project('FitTrackMobile', ['flutter'], 71, 'stale', [['build', 1.4 * GB], ['.dart_tool', 0.5 * GB]]),
    project('AdminDashboard', ['node', 'dotnet'], 0, 'active', [['node_modules', 3.1 * GB]], 'build'),
    project('NotesApp', ['flutter'], 16, 'dirty', [['build', 1.4 * GB]]),
  ];
  const nugetPkgs = [
    {packageId: 'microsoft.netcore.app.runtime.win-x64', usedVersions: [{version: '8.0.11', projectCount: 9}], unusedVersions: ['6.0.36', '7.0.20'].map(v => ({id: `n_rt_${v}`, packageId: 'microsoft.netcore.app.runtime.win-x64', version: v, path: '', bytes: 300 * MB, downloaded: ''})), unusedBytes: 600 * MB, totalBytes: 900 * MB},
    {packageId: 'grpc.tools', usedVersions: [], unusedVersions: ['2.54.0', '2.62.0'].map(v => ({id: `n_grpc_${v}`, packageId: 'grpc.tools', version: v, path: '', bytes: 130 * MB, downloaded: ''})), unusedBytes: 260 * MB, totalBytes: 390 * MB},
    {packageId: 'newtonsoft.json', usedVersions: [{version: '13.0.3', projectCount: 24}], unusedVersions: [{id: 'n_nj', packageId: 'newtonsoft.json', version: '12.0.3', path: '', bytes: 3 * MB, downloaded: ''}], unusedBytes: 3 * MB, totalBytes: 9 * MB},
  ];
  const nugetUnused = nugetPkgs.reduce((s, p) => s + p.unusedBytes, 0);
  return {
    scannedAt: new Date().toISOString(), durationSeconds: 12.4, roots: settings.scanRoots, projects,
    nuGet: {cachePath: 'C:\\Users\\dev\\.nuget\\packages', exists: true, versionCount: 1284, usedVersionCount: 372, unusedVersionCount: 5, totalBytes: 7.9 * GB, unusedBytes: nugetUnused, projectsWithAssets: 41, projectsWithoutAssets: 3, packages: nugetPkgs},
    caches: [
      {key: 'npm', label: 'npm', path: 'C:\\Users\\dev\\AppData\\Local\\npm-cache', exists: true, bytes: 1.6 * GB},
      {key: 'pub', label: 'pub (Flutter)', path: 'C:\\Users\\dev\\AppData\\Local\\Pub\\Cache', exists: true, bytes: 1.1 * GB},
      {key: 'gradle', label: 'Gradle', path: 'C:\\Users\\dev\\.gradle\\caches', exists: false, bytes: 0},
      {key: 'temp', label: 'Temp', path: 'C:\\Users\\dev\\AppData\\Local\\Temp', exists: true, bytes: 0.4 * GB},
    ],
    folders: [{
      key: 'desktop', label: 'Masaüstü', path: 'C:\\Users\\dev\\Desktop', totalFiles: 42, keptFiles: 9,
      suggestions: [
        {id: 'desktop:screenshots', title: 'Ekran görüntüleri', action: 'move', targetLabel: 'Masaüstü\\Ekran Görüntüleri', reason: 'Adı ekran görüntüsü kalıbına uyan görseller', bytes: 48 * MB, files: [1, 2, 3].map(i => ({id: `d_ss${i}`, name: `Ekran görüntüsü 2026-11-0${i}.png`, path: '', bytes: 16 * MB, modified: '', target: ''}))},
        {id: 'desktop:installers', title: 'Kurulum dosyaları', action: 'move', targetLabel: 'Masaüstü\\Kurulum Dosyaları', reason: 'Kurulum paketleri; çoğu kurulduktan sonra gerekmez', bytes: 820 * MB, files: [{id: 'd_i1', name: 'dotnet-sdk-9.0.100-win-x64.exe', path: '', bytes: 220 * MB, modified: '', target: ''}, {id: 'd_i2', name: 'Docker Desktop Installer.exe', path: '', bytes: 600 * MB, modified: '', target: ''}]},
        {id: 'desktop:shortcuts', title: 'Uygulama kısayolları', action: 'move', targetLabel: 'Masaüstü\\Kısayollar', reason: 'Program ve web kısayolları; klasörün içinden de çalışırlar', bytes: 12 * 1024, files: ['Visual Studio 2026.lnk', 'Postman.lnk', 'SSMS 21.lnk', 'Azure Portal.url'].map((n, i) => ({id: `d_sc${i}`, name: n, path: '', bytes: 3 * 1024, modified: '', target: ''}))},
        {id: 'desktop:text', title: 'Metin belgeleri', action: 'move', targetLabel: 'Masaüstü\\Metin Belgeleri', reason: 'TXT, Markdown, RTF ve ODT', bytes: 96 * 1024, files: ['notlar.txt', 'toplanti.md', 'sunucu-listesi.txt'].map((n, i) => ({id: `d_tx${i}`, name: n, path: '', bytes: 32 * 1024, modified: '', target: ''}))},
        {id: 'desktop:dev', title: 'Geliştirici dosyaları', action: 'move', targetLabel: 'Masaüstü\\Geliştirici Dosyaları', reason: 'Kod, JSON/XML/YAML, betik, sertifika ve yapılandırma dosyaları', bytes: 410 * 1024, files: ['appsettings.Production.json', 'deploy.ps1', 'docker-compose.yml', 'test.http'].map((n, i) => ({id: `d_dv${i}`, name: n, path: '', bytes: 100 * 1024, modified: '', target: ''}))},
        {id: 'desktop:duplicates', title: 'Kopyalar', action: 'delete', targetLabel: 'Sil', reason: 'İçeriği birebir aynı dosyalar; her gruptan en yenisi kalır', bytes: 2 * MB, files: [{id: 'd_dup', name: 'rapor (1).xlsx', path: '', bytes: 2 * MB, modified: '', target: 'Kopyası kalıyor: rapor.xlsx'}]},
      ],
    }, {
      key: 'documents', label: 'Belgeler', path: 'C:\\Users\\dev\\Documents', totalFiles: 27, keptFiles: 6,
      suggestions: [
        {id: 'documents:documents', title: 'Excel, Word ve PDF', action: 'move', targetLabel: 'Belgeler\\Office ve PDF', reason: 'Excel, Word, PowerPoint, CSV ve PDF', bytes: 64 * MB, files: ['Bütçe 2026.xlsx', 'Sözleşme.pdf', 'Sunum.pptx', 'Rapor.docx'].map((n, i) => ({id: `o_doc${i}`, name: n, path: '', bytes: 16 * MB, modified: '', target: ''}))},
        {id: 'documents:text', title: 'Metin belgeleri', action: 'move', targetLabel: 'Belgeler\\Metin Belgeleri', reason: 'TXT, Markdown, RTF ve ODT', bytes: 40 * 1024, files: ['yapılacaklar.txt', 'readme.md'].map((n, i) => ({id: `o_tx${i}`, name: n, path: '', bytes: 20 * 1024, modified: '', target: ''}))},
        {id: 'documents:duplicates', title: 'Kopyalar', action: 'delete', targetLabel: 'Sil', reason: 'İçeriği birebir aynı dosyalar; her gruptan en yenisi kalır', bytes: 16 * MB, files: [{id: 'o_dup', name: 'Bütçe 2026 (1).xlsx', path: '', bytes: 16 * MB, modified: '', target: 'Kopyası kalıyor: Bütçe 2026.xlsx'}]},
      ],
    }, {
      key: 'downloads', label: 'İndirilenler', path: 'C:\\Users\\dev\\Downloads', totalFiles: 118, keptFiles: 4,
      suggestions: [
        {id: 'downloads:installers', title: 'Kurulum dosyaları', action: 'move', targetLabel: 'İndirilenler\\Kurulum Dosyaları', reason: 'Kurulum paketleri; çoğu kurulduktan sonra gerekmez, klasörden silebilirsin', bytes: 310 * MB, files: [{id: 'w_i1', name: 'node-v24.1.0-x64.msi', path: '', bytes: 30 * MB, modified: '', target: ''}, {id: 'w_i2', name: 'Postman-win64-Setup.exe', path: '', bytes: 280 * MB, modified: '', target: ''}]},
        {id: 'downloads:documents', title: 'Excel, Word ve PDF', action: 'move', targetLabel: 'İndirilenler\\Belgeler', reason: 'Excel, Word, PowerPoint, CSV ve PDF', bytes: 22 * MB, files: ['fatura-2026-11.pdf', 'ekstre.pdf', 'liste.xlsx'].map((n, i) => ({id: `w_doc${i}`, name: n, path: '', bytes: 7 * MB, modified: '', target: ''}))},
        {id: 'downloads:oldInstallers', title: 'Eski kurulum dosyaları', action: 'delete', targetLabel: 'Sil', reason: '30 günden eski kurulum paketleri; gerekirse yenisi indirilir', bytes: 1.9 * GB, files: [{id: 'w_oi1', name: 'VisualStudioSetup.exe', path: '', bytes: 4 * MB, modified: '', target: ''}, {id: 'w_oi2', name: 'SQLServer2022-x64-ENU.iso.exe', path: '', bytes: 1.4 * GB, modified: '', target: ''}, {id: 'w_oi3', name: 'Docker Desktop Installer.exe', path: '', bytes: 0.5 * GB, modified: '', target: ''}]},
        {id: 'downloads:largeOld', title: 'Büyük ve eski indirmeler', action: 'delete', targetLabel: 'Sil', reason: "50 MB'tan büyük, 90 gündür değişmemiş dosyalar", bytes: 6.2 * GB, files: [{id: 'w_lo1', name: 'ubuntu-24.04-desktop-amd64.iso', path: '', bytes: 5.7 * GB, modified: '', target: ''}, {id: 'w_lo2', name: 'toplanti-kaydi.mp4', path: '', bytes: 0.5 * GB, modified: '', target: ''}]},
        {id: 'downloads:unpacked', title: 'Açılmış arşivler', action: 'delete', targetLabel: 'Sil', reason: 'Yanında aynı adlı klasör olan zip, rar ve 7z; içerik zaten açılmış', bytes: 340 * MB, files: [{id: 'w_up1', name: 'proje-kaynak.zip', path: '', bytes: 340 * MB, modified: '', target: 'Açılmış hali: proje-kaynak'}]},
        {id: 'downloads:partial', title: 'Yarım kalmış indirmeler', action: 'delete', targetLabel: 'Sil', reason: 'Tamamlanmamış indirme ve geçici dosyalar (1 günden eski)', bytes: 120 * MB, files: [{id: 'w_pa1', name: 'video.mp4.crdownload', path: '', bytes: 120 * MB, modified: '', target: ''}]},
        {id: 'downloads:duplicates', title: 'Kopyalar', action: 'delete', targetLabel: 'Sil', reason: 'İçeriği birebir aynı dosyalar; her gruptan en yenisi kalır', bytes: 14 * MB, files: [{id: 'w_dup', name: 'fatura-2026-11 (1).pdf', path: '', bytes: 7 * MB, modified: '', target: 'Kopyası kalıyor: fatura-2026-11.pdf'}, {id: 'w_dup2', name: 'liste (2).xlsx', path: '', bytes: 7 * MB, modified: '', target: 'Kopyası kalıyor: liste.xlsx'}]},
      ],
    }],
    xcode: null,
    drives,
    reclaimableBytes: projects.filter(p => p.defaultSelected).reduce((s, p) => s + p.totalBytes, 0) + nugetUnused,
  };
}

const DISK_USE: Record<string, Record<DiskCategory, number>> = {
  'C:\\': {dev: 96, apps: 118, games: 0, video: 22, archive: 31, photo: 14, docs: 18, system: 74, other: 58},
  'D:\\': {dev: 121, apps: 0, games: 212, video: 141, archive: 54, photo: 38, docs: 12, system: 0, other: 12},
};

function entry(name: string, dir: string, category: DiskCategory, gb: number, daysAgo: number, isLocked = false, note: string | null = null): DiskEntry {
  const path = dir.endsWith('\\') ? dir + name : `${dir}\\${name}`;
  return {id: `f_${name}`, name, path, drive: path.slice(0, 3), category, bytes: gb * GB, modified: new Date(Date.now() - daysAgo * 86_400_000).toISOString(), isLocked, note};
}

function sampleDisk(): DiskReport {
  return {
    scannedAt: new Date().toISOString(), durationSeconds: 94,
    drives: drives.map(d => ({
      ...d, scannedBytes: Object.values(DISK_USE[d.name]).reduce((s, v) => s + v, 0) * GB, fileCount: 812_000, inaccessibleDirs: 14,
      categories: (Object.entries(DISK_USE[d.name]) as [DiskCategory, number][]).map(([key, v]) => ({key, bytes: v * GB, files: Math.round(v * 900)})),
    })),
    files: [
      entry('docker_data.vhdx', 'C:\\Users\\dev\\AppData\\Local\\Docker\\wsl\\disk', 'dev', 38.2, 0, false, 'Docker Desktop diski; Docker içinden küçültülür'),
      entry('pagefile.sys', 'C:\\', 'system', 24, 0, true, 'Windows sayfa dosyası; boyutu Sistem ayarlarından değişir'),
      entry('ext4.vhdx', 'C:\\Users\\dev\\AppData\\Local\\Packages\\CanonicalGroupLimited.Ubuntu\\LocalState', 'dev', 21.4, 1, false, 'WSL Linux diski'),
      entry('content0.pak', 'D:\\SteamLibrary\\steamapps\\common\\Game', 'games', 18.3, 95),
      entry('hiberfil.sys', 'C:\\', 'system', 12.8, 0, true, 'Hazırda bekletme dosyası; powercfg /h off ile kapanır'),
      entry('AppDb_full_2026-10.bak', 'D:\\Yedekler', 'archive', 9.6, 62),
      entry('userdata-qemu.img', 'C:\\Users\\dev\\.android\\avd\\Pixel_7.avd', 'dev', 7.9, 48),
      entry('Win11_24H2_Turkish_x64.iso', 'D:\\İndirilenler', 'archive', 6.1, 214),
      entry('Teklifler_arsiv.pst', 'C:\\Users\\dev\\Documents\\Outlook Dosyaları', 'docs', 5.4, 0, false, 'Outlook veri dosyası; Outlook açıkken taşınamaz'),
      entry('toplanti-kaydi-2025-11.mp4', 'D:\\Videolar\\Toplantılar', 'video', 4.8, 380),
      entry('IMG_4512.MOV', 'D:\\Resimler\\2024-Tatil', 'video', 3.2, 240),
      entry('Panorama.tif', 'D:\\Resimler\\2025', 'photo', 1.2, 150),
    ],
    folders: [
      entry('Game', 'D:\\SteamLibrary\\steamapps\\common', 'games', 96, 95),
      entry('Toplantılar', 'D:\\Videolar', 'video', 88, 12),
      entry('Microsoft Visual Studio', 'C:\\Program Files', 'apps', 28.4, 2, true),
      entry('WinSxS', 'C:\\Windows', 'system', 14.6, 30, true, 'Windows bileşen deposu; Disk Temizleme ile küçültülür'),
      entry('packages', 'C:\\Users\\dev\\.nuget', 'dev', 7.9, 0, false, 'Kullanılmayan sürümler için Paket önbellekleri sayfasına bak'),
      entry('Temp', 'C:\\Users\\dev\\AppData\\Local', 'other', 3.8, 0, false, 'Geçici dosyalar'),
    ],
  };
}

let disk: DiskReport | null = null;

// Open the preview with ?platform=macos to see the macOS wording and the Xcode page.
const platform: Platform = new URLSearchParams(location.search).get('platform') === 'macos' ? 'macos' : 'windows';

function xitem(kind: XcodeItem['kind'], name: string, detail: string, gb: number, daysAgo: number | null, recommended: boolean, isLocked = false, note: string | null = null): XcodeItem {
  const id = `x_${name.replace(/\W+/g, '_')}`;
  return {
    id, kind, name, detail, path: kind === 'dir' ? `/Users/dev/Library/Developer/Xcode/${name}` : null, bytes: gb * GB,
    lastUsed: daysAgo === null ? null : new Date(Date.now() - daysAgo * 86_400_000).toISOString(), recommended, isLocked, note, handle: null,
  };
}

function group(key: XcodeGroup['key'], title: string, description: string, items: XcodeItem[]): XcodeGroup {
  return {key, title, description, items, bytes: items.reduce((s, i) => s + i.bytes, 0)};
}

function sampleXcode(): XcodeReport {
  const groups = [
    group('runtimes', 'Simülatör sürümleri', 'Eski iOS, watchOS, tvOS ve visionOS simülatör sürümleri. Gerekirse Xcode > Settings > Components\'tan yeniden indirilir.', [
      xitem('simRuntime', 'iOS 16.4 (20E247)', 'Son kullanım 3 Mar 2025', 6.9, 650, true),
      xitem('simRuntime', 'iOS 17.5 (21F79)', 'Son kullanım 12 Eyl 2025', 7.4, 460, true),
      xitem('simRuntime', 'iOS 18.2 (22C150)', 'Son kullanım dün', 8.1, 1, false, false, 'Bu platformun en yeni sürümü'),
      xitem('simRuntime', 'watchOS 10.5 (21T575)', 'Hiç kullanılmamış', 4.2, null, false, true, 'Xcode ile birlikte gelir; Xcode\'la birlikte kaldırılır'),
    ]),
    group('devices', 'Simülatör cihazları', 'Simülatör cihazları ve içlerindeki uygulama verileri.', [
      xitem('simDevice', 'iPhone 14 Pro', 'iOS 16.4 · son açılış 3 Mar 2025', 2.4, 650, true, false, 'Kullanılamıyor: simülatör sürümü yok'),
      xitem('simDevice', 'iPad Air (5th generation)', 'iOS 17.5 · son açılış 12 Eyl 2025', 1.1, 460, true),
      xitem('simDevice', 'iPhone 16', 'iOS 18.2 · son açılış bugün', 3.6, 0, false, true, 'Açık; silmeden önce kapat'),
    ]),
    group('deviceSupport', 'Cihaz destek dosyaları', 'Gerçek cihaz bağlandığında indirilen sembol dosyaları.', [
      xitem('dir', 'iOS 16.6.1 (20G81)', 'Son değişiklik 20 Ara 2024', 3.8, 730, true),
      xitem('dir', 'iOS 17.6 (21G80)', 'Son değişiklik 2 Ağu 2025', 4.1, 500, true),
      xitem('dir', 'iOS 18.2 (22C152)', 'Son değişiklik 4 Ara 2026', 4.4, 14, false, false, 'Bu platformun en yeni sürümü'),
    ]),
    group('derivedData', 'DerivedData', 'Projelerin derleme çıktıları ve indeksleri. Bir sonraki derlemede yeniden oluşur.', [
      xitem('dir', 'ShopApp.xcworkspace', '/Users/dev/Developer/ShopApp/ShopApp.xcworkspace', 5.2, 2, false),
      xitem('dir', 'OldDemo.xcodeproj', 'Proje bulunamadı: /Users/dev/Desktop/OldDemo/OldDemo.xcodeproj', 2.7, 300, true, false, 'Projesi artık yok'),
      xitem('dir', 'Runner.xcworkspace', '/Users/dev/Developer/mobile_app/ios/Runner.xcworkspace', 1.9, 120, true),
    ]),
    group('archives', 'Arşivler', 'Product > Archive ile alınan derlemeler; dSYM dosyalarını içerir.', [
      xitem('dir', 'ShopApp 2.4.0 (118)', 'Arşivlendi 1 Ara 2026', 0.42, 17, false, false, 'Bu uygulamanın en yeni iki arşivinden biri'),
      xitem('dir', 'ShopApp 2.3.1 (112)', 'Arşivlendi 10 Eki 2026', 0.41, 69, false, false, 'Bu uygulamanın en yeni iki arşivinden biri'),
      xitem('dir', 'ShopApp 2.0.0 (90)', 'Arşivlendi 15 Oca 2026', 0.38, 337, true),
    ]),
    group('caches', 'Önbellekler', 'Xcode\'un yeniden oluşturduğu önbellekler. Silmeden önce Xcode\'u kapat.', [
      xitem('dir', 'Modül önbelleği', "Derlenmiş Clang/Swift modülleri; ilk derlemede yeniden oluşur", 1.6, 1, true),
      xitem('dir', 'SwiftUI önizlemeleri', 'Önizleme simülatörleri ve derlemeleri', 3.1, 5, true),
    ]),
  ];
  const all = groups.flatMap(g => g.items);
  return {
    developerFolderFound: true, simctlAvailable: true, groups,
    totalBytes: all.reduce((s, i) => s + i.bytes, 0),
    recommendedBytes: all.filter(i => i.recommended && !i.isLocked).reduce((s, i) => s + i.bytes, 0),
  };
}

let cpu = 18;
function sampleMetrics(): SystemMetrics {
  cpu = Math.min(95, Math.max(3, cpu + (Math.random() - 0.5) * 14));
  return {
    at: new Date().toISOString(), cpuPercent: Math.round(cpu * 10) / 10, ramUsedBytes: 21.4 * GB + Math.random() * GB, ramTotalBytes: 32 * GB,
    ...(platform === 'macos'
      ? {diskActivePercent: null, diskReadBytesPerSec: null, diskWriteBytesPerSec: null}
      : {diskActivePercent: Math.round(Math.random() * 30), diskReadBytesPerSec: Math.random() * 40 * MB, diskWriteBytesPerSec: Math.random() * 12 * MB}),
    uptimeSeconds: 3 * 86_400 + 5 * 3600,
  };
}
let metricsTimer: ReturnType<typeof setInterval> | undefined;
let scan: ScanResult | null = null;
const history: Operation[] = [];

function op(kind: Operation['kind'], title: string, bytes: number): Operation {
  return {
    id: `op-${Date.now()}`, time: new Date().toISOString(), kind, title, detail: '', bytes,
    mode: kind === 'desktop' ? 'move' : 'quarantine', expiresAt: new Date(Date.now() + 7 * 86_400_000).toISOString(),
    state: 'active', items: bytes > 0 ? [{from: 'mock', to: '', bytes, restored: false}] : [], errors: [],
  };
}

const wait = (ms: number) => new Promise(r => setTimeout(r, ms));

export async function mockCall<T>(method: string, params: Record<string, unknown>, emit: (event: string, data: unknown) => void): Promise<T> {
  await wait(150);
  const ids = new Set((params.ids as string[] | undefined) ?? []);
  switch (method) {
    case 'getState':
      // Stand-in for the host's once-a-second "metrics" event.
      metricsTimer ??= setInterval(() => emit('metrics', {system: sampleMetrics(), drives}), 1000);
      return {settings, scan, scanning: false, disk, diskScanning: false, drives, history, metrics: sampleMetrics(), alertStatus, version: 'mock', platform} satisfies AppStateSnapshot as T;
    case 'scan':
      for (const [i, phase] of (['projects', 'measure', 'nuget', 'caches', 'desktop', 'xcode'] as const).entries()) {
        emit('scanProgress', {phase, current: 'D:\\Projects\\…', projectsFound: i * 2});
        await wait(250);
      }
      scan = {...sampleScan(), xcode: platform === 'macos' ? sampleXcode() : null};
      return scan as T;
    case 'cleanArtifacts': {
      await wait(900);
      if (!scan) throw new Error('Önce tarama yapılmalı.');
      const freed = scan.projects.flatMap(p => p.artifacts).filter(a => ids.has(a.id)).reduce((s, a) => s + a.bytes, 0);
      scan = {...scan, projects: scan.projects.map(p => ({...p, artifacts: p.artifacts.filter(a => !ids.has(a.id))})).filter(p => p.artifacts.length > 0).map(p => ({...p, totalBytes: p.artifacts.reduce((s, a) => s + a.bytes, 0)}))};
      const o = op('artifacts', `Build temizliği`, freed);
      history.unshift(o);
      return {operation: o, scan, disk} as T;
    }
    case 'cleanPackages': {
      await wait(900);
      if (!scan) throw new Error('Önce tarama yapılmalı.');
      const packages = scan.nuGet.packages.map(p => ({...p, unusedVersions: p.unusedVersions.filter(v => !ids.has(v.id))})).map(p => ({...p, unusedBytes: p.unusedVersions.reduce((s, v) => s + v.bytes, 0)}));
      const o = op('packages', `NuGet · ${ids.size} kullanılmayan sürüm`, scan.nuGet.unusedBytes);
      scan = {...scan, nuGet: {...scan.nuGet, packages, unusedBytes: packages.reduce((s, p) => s + p.unusedBytes, 0), unusedVersionCount: packages.reduce((s, p) => s + p.unusedVersions.length, 0)}};
      history.unshift(o);
      return {operation: o, scan, disk} as T;
    }
    case 'applyFolders': {
      await wait(900);
      if (!scan) throw new Error('Önce tarama yapılmalı.');
      const action = params.mode === 'move' ? 'move' : 'delete';
      const chosen = scan.folders.flatMap(r => r.suggestions).filter(s => ids.has(s.id) && s.action === action);
      const o = {...op('desktop', `Klasör düzeni · ${chosen.reduce((n, s) => n + s.files.length, 0)} dosya`, chosen.reduce((n, s) => n + s.bytes, 0)), mode: params.mode as Operation['mode']};
      const done = new Set(chosen.map(s => s.id));
      scan = {...scan, folders: scan.folders.map(r => ({...r, suggestions: r.suggestions.filter(s => !done.has(s.id))}))};
      history.unshift(o);
      return {operation: o, scan, disk} as T;
    }
    case 'cleanXcode': {
      await wait(900);
      if (!scan?.xcode) throw new Error('Xcode verisi yok.');
      const x = scan.xcode;
      const chosen = x.groups.flatMap(g => g.items).filter(i => ids.has(i.id) && !i.isLocked);
      const o = {...op('xcode', `Xcode · ${chosen.length} öğe`, chosen.reduce((s, i) => s + i.bytes, 0)), mode: params.mode as Operation['mode'], expiresAt: null};
      const groups = x.groups.map(g => ({...g, items: g.items.filter(i => !ids.has(i.id) || i.isLocked)})).map(g => ({...g, bytes: g.items.reduce((s, i) => s + i.bytes, 0)})).filter(g => g.items.length > 0);
      const all = groups.flatMap(g => g.items);
      scan = {...scan, xcode: {...x, groups, totalBytes: all.reduce((s, i) => s + i.bytes, 0), recommendedBytes: all.filter(i => i.recommended && !i.isLocked).reduce((s, i) => s + i.bytes, 0)}};
      history.unshift(o);
      return {operation: o, scan, disk} as T;
    }
    case 'undo': {
      await wait(900);
      const o = history.find(h => h.id === params.id);
      if (o) o.state = 'undone';
      return {operation: o, history, scan, disk} as T;
    }
    case 'getHistory':
      return history as T;
    case 'saveSettings':
      settings = params.settings as AppSettings;
      if (typeof params.smtpPassword === 'string') alertStatus = {...alertStatus, hasPassword: params.smtpPassword.length > 0};
      return {settings, alertStatus} as T;
    case 'sendTestMail': {
      const a = params.alerts as AlertSettings;
      await wait(1200);
      if (!a.smtpHost || !a.toAddress || !a.fromAddress) throw new Error('SMTP sunucusu, gönderen ve alıcı adresi gerekli.');
      return a.toAddress as T;
    }
    case 'getDrives':
      return drives as T;
    case 'scanDisk':
      for (let i = 1; i <= 6; i++) {
        emit('diskProgress', {drive: i < 4 ? 'C:\\' : 'D:\\', current: 'C:\\Users\\dev\\AppData\\…', files: i * 120_000, bytes: i * 90 * GB});
        await wait(300);
      }
      disk = sampleDisk();
      return disk as T;
    case 'removeDiskFiles': {
      await wait(900);
      if (!disk) throw new Error('Önce disk taraması yapılmalı.');
      const gone = disk.files.filter(f => ids.has(f.id) && !f.isLocked);
      const freed = gone.reduce((s, f) => s + f.bytes, 0);
      disk = {...disk, files: disk.files.filter(f => !ids.has(f.id) || f.isLocked)};
      const mode = params.mode as Operation['mode'];
      const verb = mode === 'trash' ? 'Çöp Kutusuna taşındı' : mode === 'delete' ? 'kalıcı silindi' : 'karantinaya alındı';
      const o: Operation = {
        ...op('disk', `Disk analizi · ${gone.length} dosya ${verb}`, freed),
        mode,
        expiresAt: mode === 'quarantine' ? new Date(Date.now() + 7 * 86_400_000).toISOString() : null,
        items: gone.map(f => ({from: f.path, to: mode === 'trash' ? 'Çöp Kutusu' : '', bytes: f.bytes, restored: false})),
      };
      history.unshift(o);
      return {operation: o, disk} as T;
    }
    case 'setProtected': {
      if (!scan) throw new Error('Önce tarama yapılmalı.');
      const p = scan.projects.find(x => x.id === params.id);
      if (!p) throw new Error('Proje bulunamadı.');
      const on = params.protected as boolean;
      settings = {...settings, protectedPaths: on ? [...settings.protectedPaths, p.rootPath] : settings.protectedPaths.filter(x => x !== p.rootPath)};
      scan = {...scan, projects: scan.projects.map(x => (x.id === p.id ? {...x, isProtected: on, defaultSelected: !on && x.status === 'stale'} : x))};
      return scan as T;
    }
    case 'setTheme':
      settings = {...settings, theme: params.theme as AppSettings['theme']};
      return settings as T;
    case 'pickFolder':
      return 'C:\\Users\\dev\\source\\repos' as T;
    case 'openFolder':
    case 'cancelScan':
    case 'cancelDiskScan':
      return true as T;
    default:
      throw new Error(`Bilinmeyen metot: ${method}`);
  }
}
