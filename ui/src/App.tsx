// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
import {useEffect} from 'react';
import type {ReactNode} from 'react';
import {AppShell} from '@astryxdesign/core/AppShell';
import {Badge} from '@astryxdesign/core/Badge';
import {Icon} from '@astryxdesign/core/Icon';
import {NavIcon} from '@astryxdesign/core/NavIcon';
import {ProgressBar} from '@astryxdesign/core/ProgressBar';
import {SegmentedControl, SegmentedControlItem} from '@astryxdesign/core/SegmentedControl';
import {SideNav, SideNavHeading, SideNavItem, SideNavSection} from '@astryxdesign/core/SideNav';
import {HStack, VStack} from '@astryxdesign/core/Stack';
import {Text} from '@astryxdesign/core/Text';
import {Theme} from '@astryxdesign/core/theme';
import {
  ArchiveBoxIcon,
  ArrowUturnLeftIcon,
  BellAlertIcon,
  ChartPieIcon,
  Cog6ToothIcon,
  ComputerDesktopIcon,
  CubeIcon,
  FolderIcon,
  MoonIcon,
  Squares2X2Icon,
  SunIcon,
  WrenchScrewdriverIcon,
} from '@heroicons/react/24/outline';
import {isHosted} from './bridge';
import {ClearoMark} from './components/ClearoMark';
import {driveTitle, formatBytes} from './format';
import {AlertsPage} from './pages/AlertsPage';
import {BuildPage} from './pages/BuildPage';
import {FoldersPage} from './pages/FoldersPage';
import {DiskPage} from './pages/DiskPage';
import {HistoryPage} from './pages/HistoryPage';
import {OverviewPage} from './pages/OverviewPage';
import {PackagesPage} from './pages/PackagesPage';
import {SettingsPage} from './pages/SettingsPage';
import {XcodePage} from './pages/XcodePage';
import {useLive} from './live';
import {useStore} from './store';
import type {Page} from './store';
import {sidebarTheme} from './theme';
import {useThemeMode} from './themeMode';
import type {ThemeMode} from './types';

// The start-up screen lives in index.html. It stays at least this long, so it never just flickers.
const SPLASH_MIN_MS = 900;

function useSplash(ready: boolean) {
  useEffect(() => {
    const splash = document.getElementById('splash');
    if (!splash) return;
    if (!ready) {
      const status = document.getElementById('splash-status');
      if (status) status.textContent = 'Son sonuçlar yükleniyor…';
      return;
    }
    const wait = Math.max(0, SPLASH_MIN_MS - performance.now());
    const hide = window.setTimeout(() => splash.classList.add('done'), wait);
    const remove = window.setTimeout(() => splash.remove(), wait + 500);
    return () => {
      window.clearTimeout(hide);
      window.clearTimeout(remove);
    };
  }, [ready]);
}

/** Free space per drive in the sidebar; reads the live sizes, so only this part redraws each second. */
function DriveMeters() {
  const {drives: known} = useStore();
  const {drives: live} = useLive();
  const drives = live.length ? live : known;
  return (
    <>
      {drives.map(d => (
        <VStack key={d.name} gap={1}>
          <HStack hAlign="between" gap={2}>
            <Text type="supporting" color="secondary">
              {driveTitle(d)}
            </Text>
            <Text type="supporting" color="secondary">
              {formatBytes(d.freeBytes)} boş
            </Text>
          </HStack>
          <ProgressBar
            label={`${d.name} doluluk`}
            isLabelHidden
            value={d.totalBytes - d.freeBytes}
            max={d.totalBytes}
            variant={d.freeBytes / d.totalBytes < 0.15 ? 'warning' : 'accent'}
          />
        </VStack>
      ))}
    </>
  );
}

export default function App() {
  const {page, go, scan, setTheme, ready, platform, settings} = useStore();
  useSplash(ready);
  const {mode} = useThemeMode();
  const buildBytes = scan?.projects.reduce((s, p) => s + p.totalBytes, 0) ?? 0;
  const pkgBytes = scan?.nuGet.unusedBytes ?? 0;
  const desktopCount = scan?.folders.reduce((n, r) => n + r.suggestions.length, 0) ?? 0;
  const xcodeBytes = scan?.xcode?.recommendedBytes ?? 0;

  const item = (key: Page, label: string, icon: typeof CubeIcon, end?: ReactNode) => (
    <SideNavItem
      label={label}
      icon={icon}
      isSelected={page === key}
      onClick={e => {
        e.preventDefault();
        go(key);
      }}
      href={`#${key}`}
      endContent={end}
    />
  );

  const footer = (
    <VStack gap={4} padding={3}>
      <VStack gap={3}>
        <Text type="label" color="accent">
          Sürücüler
        </Text>
        <DriveMeters />
      </VStack>
      <SegmentedControl label="Tema" value={mode} onChange={v => void setTheme(v as ThemeMode)} size="sm" layout="fill">
        <SegmentedControlItem value="light" label="Açık" icon={<Icon icon={SunIcon} size="sm" />} />
        <SegmentedControlItem value="dark" label="Koyu" icon={<Icon icon={MoonIcon} size="sm" />} />
        <SegmentedControlItem value="system" label="Sistem" icon={<Icon icon={ComputerDesktopIcon} size="sm" />} />
      </SegmentedControl>
    </VStack>
  );

  return (
    <AppShell
      contentPadding={0}
      sideNav={
        // The sidebar stays dark in both modes, like a dark app header.
        <Theme theme={sidebarTheme} mode="dark">
          <SideNav
            header={
              <SideNavHeading
                heading="Clearo"
                subheading={isHosted ? 'Temizlik & düzen' : 'Tarayıcı önizleme (örnek veri)'}
                icon={<NavIcon icon={<Icon icon={ClearoMark} size="sm" />} />}
              />
            }
            footer={footer}>
            <SideNavSection title="Menü" isHeaderHidden>
              {item('overview', 'Genel Bakış', Squares2X2Icon)}
              {item('build', 'Build artıkları', CubeIcon, scan ? <Text type="supporting" color="secondary">{formatBytes(buildBytes)}</Text> : undefined)}
              {item('packages', 'Paket önbellekleri', ArchiveBoxIcon, scan ? <Text type="supporting" color="secondary">{formatBytes(pkgBytes)}</Text> : undefined)}
              {platform === 'macos' &&
          item('xcode', 'Xcode & simülatörler', WrenchScrewdriverIcon, scan?.xcode ? <Text type="supporting" color="secondary">{formatBytes(xcodeBytes)}</Text> : undefined)}
        {item('desktop', 'Klasör düzeni', FolderIcon, desktopCount ? <Badge label={String(desktopCount)} variant="orange" /> : undefined)}
              {item('disk', 'Disk analizi', ChartPieIcon)}
              {item('history', 'Geçmiş & geri al', ArrowUturnLeftIcon)}
              {item('alerts', 'Bildirimler', BellAlertIcon, settings?.alerts.enabled ? <Badge label="Açık" variant="green" /> : undefined)}
              {item('settings', 'Kurallar & ayarlar', Cog6ToothIcon)}
            </SideNavSection>
          </SideNav>
        </Theme>
      }>
      {page === 'overview' && <OverviewPage />}
      {page === 'build' && <BuildPage />}
      {page === 'packages' && <PackagesPage />}
  {page === 'xcode' && <XcodePage />}
      {page === 'desktop' && <FoldersPage />}
      {page === 'disk' && <DiskPage />}
      {page === 'history' && <HistoryPage />}
      {page === 'alerts' && <AlertsPage />}
      {page === 'settings' && <SettingsPage />}
    </AppShell>
  );
}
