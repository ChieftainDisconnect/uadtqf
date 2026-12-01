import {createContext, startTransition, useCallback, useContext, useEffect, useMemo, useState} from 'react';
import type {ReactNode} from 'react';
import {useToast} from '@astryxdesign/core/Toast';
import {call, on} from './bridge';
import {formatBytes} from './format';
import {LiveProvider} from './live';
import {useThemeMode} from './themeMode';
import type {ActionResult, AlertSettings, AlertStatus, AppSettings, AppStateSnapshot, DiskActionResult, DiskProgress, DiskRemoveMode, DiskReport, FolderApplyMode, DriveSummary, Operation, Platform, SaveSettingsResult, ScanProgress, ScanResult, SystemMetrics, ThemeMode, UndoResult, XcodeRemoveMode} from './types';

export type Page = 'overview' | 'build' | 'packages' | 'xcode' | 'desktop' | 'disk' | 'history' | 'alerts' | 'settings';

interface Store {
  page: Page;
  go: (page: Page) => void;
  ready: boolean;
  /** Which shell runs the page; decides wording (Recycle Bin / Trash) and the Xcode page. */
  platform: Platform;
  settings: AppSettings | null;
  scan: ScanResult | null;
  scanning: boolean;
  progress: ScanProgress | null;
  history: Operation[];
  startScan: () => Promise<void>;
  cancelScan: () => void;
  // Actions resolve true when the host finished the work, false when it failed (a toast says why).
  cleanArtifacts: (ids: string[]) => Promise<boolean>;
  cleanPackages: (ids: string[]) => Promise<boolean>;
  applyFolders: (ids: string[], mode: FolderApplyMode) => Promise<boolean>;
  cleanXcode: (ids: string[], mode: XcodeRemoveMode) => Promise<boolean>;
  undo: (id: string) => Promise<boolean>;
  /** Saves the settings; smtpPassword: undefined keeps the stored password, '' removes it. */
  saveSettings: (s: AppSettings, smtpPassword?: string) => Promise<boolean>;
  sendTestMail: (alerts: AlertSettings, smtpPassword?: string) => Promise<boolean>;
  alertStatus: AlertStatus | null;
  pickFolder: () => Promise<string | null>;
  openFolder: (id: string) => void;
  /** Drives as of the last scan or start-up; live sizes come from useLive(). */
  drives: DriveSummary[];
  disk: DiskReport | null;
  diskScanning: boolean;
  diskProgress: DiskProgress | null;
  startDiskScan: (drives?: string[]) => Promise<void>;
  cancelDiskScan: () => void;
  removeDiskFiles: (ids: string[], mode: DiskRemoveMode) => Promise<boolean>;
  setProtected: (projectId: string, isProtected: boolean) => Promise<boolean>;
  setTheme: (theme: ThemeMode) => Promise<void>;
}

const Ctx = createContext<Store | null>(null);

export function useStore(): Store {
  const s = useContext(Ctx);
  if (!s) throw new Error('StoreProvider eksik');
  return s;
}

export function StoreProvider({children}: {children: ReactNode}) {
  const showToast = useToast();
  const [page, setPage] = useState<Page>('overview');
  const [ready, setReady] = useState(false);
  const [platform, setPlatform] = useState<Platform>('windows');
  const [settings, setSettings] = useState<AppSettings | null>(null);
  const [scan, setScan] = useState<ScanResult | null>(null);
  const [scanning, setScanning] = useState(false);
  const [progress, setProgress] = useState<ScanProgress | null>(null);
  const [history, setHistory] = useState<Operation[]>([]);
  const [drives, setDrives] = useState<DriveSummary[]>([]);
  const [initialMetrics, setInitialMetrics] = useState<SystemMetrics | null>(null);
  const [alertStatus, setAlertStatus] = useState<AlertStatus | null>(null);
  const [disk, setDisk] = useState<DiskReport | null>(null);
  const [diskScanning, setDiskScanning] = useState(false);
  const [diskProgress, setDiskProgress] = useState<DiskProgress | null>(null);
  const {setMode} = useThemeMode();

  const fail = useCallback(
    (e: unknown) => showToast({body: e instanceof Error ? e.message : String(e), type: 'error', uniqueID: 'error'}),
    [showToast],
  );

  const refreshHistory = useCallback(() => call<Operation[]>('getHistory').then(setHistory).catch(fail), [fail]);

  useEffect(() => {
    const off = on<ScanProgress>('scanProgress', setProgress);
    const offDisk = on<DiskProgress>('diskProgress', setDiskProgress);
    const offAlert = on<AlertStatus>('alertStatus', setAlertStatus);
    call<AppStateSnapshot>('getState')
      .then(s => {
        setSettings(s.settings);
        setPlatform(s.platform ?? 'windows');
        setScan(s.scan);
        setScanning(s.scanning);
        setHistory(s.history);
        setDrives(s.drives);
        setDisk(s.disk);
        setDiskScanning(s.diskScanning);
        setMode(s.settings.theme);
        setInitialMetrics(s.metrics ?? null);
        setAlertStatus(s.alertStatus ?? null);
      })
      .catch(fail)
      .finally(() => setReady(true));
    return () => {
      off();
      offDisk();
      offAlert();
    };
  }, [fail, setMode]);

  const startDiskScan = useCallback(
    async (only?: string[]) => {
      setDiskScanning(true);
      setDiskProgress(null);
      try {
        setDisk(await call<DiskReport>('scanDisk', {drives: only ?? []}));
        setDrives(await call<DriveSummary[]>('getDrives'));
      } catch (e) {
        fail(e);
      } finally {
        setDiskScanning(false);
        setDiskProgress(null);
      }
    },
    [fail],
  );

  const startScan = useCallback(async () => {
    setScanning(true);
    setProgress(null);
    try {
      const result = await call<ScanResult>('scan');
      setScan(result);
      setDrives(result.drives);
    } catch (e) {
      fail(e);
    } finally {
      setScanning(false);
      setProgress(null);
    }
  }, [fail]);

  const report = useCallback(
    (r: ActionResult) => {
      // The new results can redraw large tables; a transition keeps the toast and buttons responsive.
      startTransition(() => {
        setScan(r.scan);
        if (r.disk) setDisk(r.disk);
      });
      void refreshHistory();
      const {operation: op} = r;
      const errors = op.errors.length ? ` · ${op.errors.length} öğe atlandı` : '';
      showToast({
        body: op.items.length ? `${op.title} · ${formatBytes(op.bytes)}${errors}` : `Hiçbir öğe işlenmedi${errors}`,
        type: op.items.length ? 'info' : 'error',
        uniqueID: op.id,
      });
    },
    [refreshHistory, showToast],
  );

  const act = useCallback(
    (method: string) => async (ids: string[], mode?: string) => {
      try {
        report(await call<ActionResult>(method, mode ? {ids, mode} : {ids}));
        return true;
      } catch (e) {
        fail(e);
        return false;
      }
    },
    [fail, report],
  );

  const value = useMemo<Store>(
    () => ({
      page,
      go: setPage,
      ready,
      platform,
      settings,
      scan,
      scanning,
      progress,
      history,
      startScan,
      cancelScan: () => void call('cancelScan').catch(fail),
      cleanArtifacts: act('cleanArtifacts'),
      cleanPackages: act('cleanPackages'),
      applyFolders: act('applyFolders'),
      cleanXcode: act('cleanXcode'),
      undo: async id => {
        try {
          const r = await call<UndoResult>('undo', {id});
          setHistory(r.history);
          startTransition(() => {
            if (r.scan) setScan(r.scan);
            if (r.disk) setDisk(r.disk);
          });
          const msg = r.operation.state === 'undone' ? 'Geri alındı' : `Kısmen geri alındı · ${r.operation.errors.length} uyarı`;
          showToast({body: `${msg}. Sonuçlar güncellendi.`, uniqueID: `undo-${id}`});
          return true;
        } catch (e) {
          fail(e);
          return false;
        }
      },
      saveSettings: async (s, smtpPassword) => {
        try {
          const r = await call<SaveSettingsResult>('saveSettings', smtpPassword === undefined ? {settings: s} : {settings: s, smtpPassword});
          setSettings(r.settings);
          setAlertStatus(r.alertStatus);
          showToast({body: 'Ayarlar kaydedildi', uniqueID: 'settings'});
          return true;
        } catch (e) {
          fail(e);
          return false;
        }
      },
      sendTestMail: async (alerts, smtpPassword) => {
        try {
          const to = await call<string>('sendTestMail', smtpPassword === undefined ? {alerts} : {alerts, smtpPassword});
          showToast({body: `Deneme e-postası gönderildi: ${to}`, uniqueID: 'test-mail'});
          return true;
        } catch (e) {
          fail(e);
          return false;
        }
      },
      alertStatus,
      pickFolder: () => call<string | null>('pickFolder').catch(e => (fail(e), null)),
      openFolder: id => void call('openFolder', {id}).catch(fail),
      drives,
      disk,
      diskScanning,
      diskProgress,
      startDiskScan,
      cancelDiskScan: () => void call('cancelDiskScan').catch(fail),
      removeDiskFiles: async (ids, mode) => {
        try {
          const r = await call<DiskActionResult>('removeDiskFiles', {ids, mode});
          startTransition(() => setDisk(r.disk));
          void refreshHistory();
          const op = r.operation;
          const errors = op.errors.length ? ` · ${op.errors.length} dosya atlandı` : '';
          showToast({
            body: op.items.length ? `${op.title} · ${formatBytes(op.bytes)}${errors}` : `Hiçbir dosya silinmedi${errors}`,
            type: op.items.length ? 'info' : 'error',
            uniqueID: op.id,
          });
          return op.items.length > 0;
        } catch (e) {
          fail(e);
          return false;
        }
      },
      setProtected: async (projectId, isProtected) => {
        try {
          const next = await call<ScanResult>('setProtected', {id: projectId, protected: isProtected});
          startTransition(() => setScan(next));
          showToast({body: isProtected ? 'Proje korunuyor, seçilmeyecek' : 'Koruma kaldırıldı', uniqueID: `protect-${projectId}`});
          return true;
        } catch (e) {
          fail(e);
          return false;
        }
      },
      setTheme: async theme => {
        setMode(theme);
        try {
          setSettings(await call<AppSettings>('setTheme', {theme}));
        } catch (e) {
          fail(e);
        }
      },
    }),
    [page, ready, platform, settings, scan, scanning, progress, history, startScan, act, fail, showToast, drives, alertStatus, disk, diskScanning, diskProgress, startDiskScan, refreshHistory, setMode],
  );

  return (
    <Ctx.Provider value={value}>
      <LiveProvider initial={initialMetrics}>{children}</LiveProvider>
    </Ctx.Provider>
  );
}
