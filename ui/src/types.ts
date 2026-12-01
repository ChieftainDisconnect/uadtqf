// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
// Mirrors DevSweep.Core records (System.Text.Json web defaults: camelCase).

export type ProjectStatus = 'active' | 'stale' | 'dirty';

export interface ArtifactDir {
  id: string;
  name: string;
  path: string;
  projectPath: string;
  bytes: number;
}

export interface ProjectFinding {
  id: string;
  name: string;
  rootPath: string;
  kinds: string[];
  projectCount: number;
  lastActivity: string | null;
  activitySource: 'commit' | 'build' | 'files';
  lastBuild: string | null;
  ageDays: number | null;
  status: ProjectStatus;
  hasGit: boolean;
  artifacts: ArtifactDir[];
  totalBytes: number;
  defaultSelected: boolean;
  isProtected: boolean;
}

export interface PackageVersionUse {
  version: string;
  projectCount: number;
}

export interface PackageVersionItem {
  id: string;
  packageId: string;
  version: string;
  path: string;
  bytes: number;
  downloaded: string;
}

export interface PackageFinding {
  packageId: string;
  usedVersions: PackageVersionUse[];
  unusedVersions: PackageVersionItem[];
  unusedBytes: number;
  totalBytes: number;
}

export interface NuGetReport {
  cachePath: string;
  exists: boolean;
  versionCount: number;
  usedVersionCount: number;
  unusedVersionCount: number;
  totalBytes: number;
  unusedBytes: number;
  projectsWithAssets: number;
  projectsWithoutAssets: number;
  packages: PackageFinding[];
}

export interface CacheInfo {
  key: string;
  label: string;
  path: string;
  exists: boolean;
  bytes: number;
}

export interface DesktopFile {
  id: string;
  name: string;
  path: string;
  bytes: number;
  modified: string;
  target: string;
}

export interface DesktopSuggestion {
  id: string;
  title: string;
  action: 'move' | 'delete';
  targetLabel: string;
  reason: string;
  files: DesktopFile[];
  bytes: number;
}

export type FolderKey = 'desktop' | 'documents' | 'downloads';

/** How a delete suggestion is carried out; "move" applies move suggestions. */
export type FolderApplyMode = 'move' | DiskRemoveMode;

export interface FolderReport {
  key: FolderKey;
  label: string;
  path: string;
  totalFiles: number;
  keptFiles: number;
  suggestions: DesktopSuggestion[];
}

export interface DriveSummary {
  name: string;
  label: string;
  isSystem: boolean;
  totalBytes: number;
  freeBytes: number;
}

export interface ScanResult {
  scannedAt: string;
  durationSeconds: number;
  roots: string[];
  projects: ProjectFinding[];
  nuGet: NuGetReport;
  caches: CacheInfo[];
  folders: FolderReport[];
  /** Xcode and simulator data; only on macOS. */
  xcode: XcodeReport | null;
  drives: DriveSummary[];
  reclaimableBytes: number;
}

export interface ScanProgress {
  phase: 'projects' | 'measure' | 'nuget' | 'caches' | 'desktop' | 'xcode' | 'done';
  current: string | null;
  projectsFound: number;
}

export interface OperationItem {
  from: string;
  to: string;
  bytes: number;
  restored: boolean;
}

export interface Operation {
  id: string;
  time: string;
  kind: 'artifacts' | 'packages' | 'desktop' | 'disk' | 'xcode';
  title: string;
  detail: string;
  bytes: number;
  mode: 'quarantine' | 'move' | 'trash' | 'delete';
  expiresAt: string | null;
  state: 'active' | 'undone' | 'partial' | 'purged' | 'failed';
  items: OperationItem[];
  errors: string[];
}

export interface AppSettings {
  scanRoots: string[];
  excludedPaths: string[];
  staleDays: number;
  nuGetKeepLatest: boolean;
  nuGetRecentDays: number;
  quarantineDays: number;
  desktopRecentDays: number;
  archiveAgeDays: number;
  oldDownloadDays: number;
  protectedPaths: string[];
  theme: ThemeMode;
  alerts: AlertSettings;
}

/** auto: SSL on port 465, STARTTLS when the server offers it on other ports. */
export type SmtpSecurity = 'auto' | 'ssl' | 'starttls' | 'none';

/** E-mail alerts when CPU or memory stays above a threshold. The SMTP password is stored apart, never here. */
export interface AlertSettings {
  enabled: boolean;
  cpuEnabled: boolean;
  cpuThreshold: number;
  ramEnabled: boolean;
  ramThreshold: number;
  /** How long the load must stay above the threshold before a mail goes out. */
  sustainSeconds: number;
  /** Minimum time between two mails about the same reading. */
  cooldownMinutes: number;
  smtpHost: string;
  smtpPort: number;
  smtpSecurity: SmtpSecurity;
  smtpUser: string;
  fromAddress: string;
  fromName: string;
  toAddress: string;
}

export interface AlertStatus {
  hasPassword: boolean;
  lastSentAt: string | null;
  lastSubject: string | null;
  lastError: string | null;
  lastErrorAt: string | null;
}

export interface SaveSettingsResult {
  settings: AppSettings;
  alertStatus: AlertStatus;
}

export type ThemeMode = 'light' | 'dark' | 'system';

export interface AppStateSnapshot {
  settings: AppSettings;
  scan: ScanResult | null;
  scanning: boolean;
  disk: DiskReport | null;
  diskScanning: boolean;
  drives: DriveSummary[];
  history: Operation[];
  metrics: SystemMetrics;
  alertStatus: AlertStatus;
  version: string;
  platform: Platform;
}

export type Platform = 'windows' | 'macos';

export interface ActionResult {
  operation: Operation;
  scan: ScanResult;
  disk: DiskReport | null;
}

export interface UndoResult {
  operation: Operation;
  history: Operation[];
  scan: ScanResult | null;
  disk: DiskReport | null;
}

export interface SystemMetrics {
  at: string;
  cpuPercent: number;
  ramUsedBytes: number;
  ramTotalBytes: number;
  /** Null where the system does not report disk activity (macOS). */
  diskActivePercent: number | null;
  diskReadBytesPerSec: number | null;
  diskWriteBytesPerSec: number | null;
  uptimeSeconds: number;
}

export interface MetricsEvent {
  system: SystemMetrics;
  drives: DriveSummary[];
}

export type DiskCategory = 'dev' | 'apps' | 'games' | 'video' | 'archive' | 'photo' | 'docs' | 'system' | 'other';

export interface DiskCategoryUse {
  key: DiskCategory;
  bytes: number;
  files: number;
}

export interface DiskEntry {
  id: string;
  name: string;
  path: string;
  drive: string;
  category: DiskCategory;
  bytes: number;
  modified: string;
  isLocked: boolean;
  note: string | null;
}

export interface DiskDriveReport {
  name: string;
  label: string;
  isSystem: boolean;
  totalBytes: number;
  freeBytes: number;
  scannedBytes: number;
  fileCount: number;
  inaccessibleDirs: number;
  categories: DiskCategoryUse[];
}

export interface DiskReport {
  scannedAt: string;
  durationSeconds: number;
  drives: DiskDriveReport[];
  files: DiskEntry[];
  folders: DiskEntry[];
}

export interface DiskProgress {
  drive: string;
  current: string | null;
  files: number;
  bytes: number;
}

export type DiskRemoveMode = 'trash' | 'quarantine' | 'delete';

export type XcodeItemKind = 'dir' | 'simDevice' | 'simRuntime';

export interface XcodeItem {
  id: string;
  kind: XcodeItemKind;
  name: string;
  detail: string;
  path: string | null;
  bytes: number;
  lastUsed: string | null;
  recommended: boolean;
  isLocked: boolean;
  note: string | null;
  handle: string | null;
}

export type XcodeGroupKey = 'runtimes' | 'devices' | 'deviceSupport' | 'derivedData' | 'archives' | 'caches';

export interface XcodeGroup {
  key: XcodeGroupKey;
  title: string;
  description: string;
  items: XcodeItem[];
  bytes: number;
}

export interface XcodeReport {
  developerFolderFound: boolean;
  simctlAvailable: boolean;
  groups: XcodeGroup[];
  totalBytes: number;
  recommendedBytes: number;
}

/** Folders go to the Trash or are deleted; simulators are always removed with simctl. */
export type XcodeRemoveMode = 'trash' | 'delete';

export interface DiskActionResult {
  operation: Operation;
  disk: DiskReport;
}