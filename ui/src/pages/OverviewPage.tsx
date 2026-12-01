// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
import {Badge} from '@astryxdesign/core/Badge';
import {Button} from '@astryxdesign/core/Button';
import {Card} from '@astryxdesign/core/Card';
import {Grid} from '@astryxdesign/core/Grid';
import {Icon} from '@astryxdesign/core/Icon';
import {ProgressBar} from '@astryxdesign/core/ProgressBar';
import {HStack, StackItem, VStack} from '@astryxdesign/core/Stack';
import {Heading, Text} from '@astryxdesign/core/Text';
import {ArrowPathIcon} from '@heroicons/react/24/outline';
import {PageFrame} from '../components/PageFrame';
import {ScanGate} from '../components/ScanGate';
import {SystemPanel} from '../components/SystemPanel';
import {driveTitle, formatBytes, formatCount, formatDateTime} from '../format';
import {useLive} from '../live';
import {useStore} from '../store';
import type {Page} from '../store';
import type {DriveSummary} from '../types';

/** Drive fullness, from the live readings once they arrive; only this grid redraws each second. */
function DriveGrid({fallback}: {fallback: DriveSummary[]}) {
  const {drives: live} = useLive();
  const {drives: known} = useStore();
  const drives = live.length ? live : known.length ? known : fallback;
  return (
    <Grid columns={{minWidth: 260}} gap={4}>
      {drives.map(d => (
        <VStack key={d.name} gap={1}>
          <HStack hAlign="between">
            <Text type="supporting">{driveTitle(d)}</Text>
            <Text type="supporting" color="secondary">
              {formatBytes(d.freeBytes)} boş / {formatBytes(d.totalBytes)}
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
    </Grid>
  );
}

type BadgeVariant = 'success' | 'warning' | 'info';

function CategoryCard(props: {
  title: string;
  value: string;
  detail: string;
  badge: string;
  variant: BadgeVariant;
  cta: string;
  to: Page;
}) {
  const {go} = useStore();
  return (
    <Card padding={5}>
      <VStack gap={2} height="100%">
        <HStack gap={2} vAlign="center">
          <StackItem size="fill">
            <Text type="label">{props.title}</Text>
          </StackItem>
          <Badge label={props.badge} variant={props.variant} />
        </HStack>
        <Text type="display-3">{props.value}</Text>
        <Text type="supporting" color="secondary">
          {props.detail}
        </Text>
        <VStack hAlign="start">
          <Button label={props.cta} variant="ghost" size="sm" onClick={() => go(props.to)} />
        </VStack>
      </VStack>
    </Card>
  );
}

export function OverviewPage() {
  const {scan, scanning, startScan, history, go, platform} = useStore();

  const artifacts = scan?.projects.flatMap(p => p.artifacts) ?? [];
  const nodeBytes = artifacts.filter(a => a.name === 'node_modules').reduce((s, a) => s + a.bytes, 0);
  const buildBytes = artifacts.filter(a => a.name !== 'node_modules').reduce((s, a) => s + a.bytes, 0);
  const staleProjects = scan?.projects.filter(p => p.status === 'stale' && p.artifacts.length > 0).length ?? 0;
  const nodeProjects = scan?.projects.filter(p => p.artifacts.some(a => a.name === 'node_modules')).length ?? 0;
  const cacheBytes = scan?.caches.reduce((s, c) => s + c.bytes, 0) ?? 0;
  const folderSuggestions = scan?.folders.flatMap(r => r.suggestions) ?? [];
  const folderFiles = folderSuggestions.reduce((s, x) => s + x.files.length, 0);
  const folderDeleteBytes = folderSuggestions.filter(x => x.action === 'delete').reduce((s, x) => s + x.bytes, 0);
  const xcode = scan?.xcode ?? null;
  const runtimeCount = xcode?.groups.find(g => g.key === 'runtimes')?.items.length ?? 0;

  return (
    <PageFrame
      title="Genel Bakış"
      description={
        scan
          ? `Son tarama ${formatDateTime(scan.scannedAt)} · ${scan.durationSeconds.toFixed(1)} sn · ${scan.projects.filter(p => p.artifacts.length > 0).length} proje`
          : 'Diski tarayıp yeniden üretilebilir dosyaları ve masaüstü dağınıklığını bulur.'
      }
      actions={
        scan && (
          <>
            <Button label="Yeniden tara" icon={<Icon icon={ArrowPathIcon} />} isLoading={scanning} onClick={() => void startScan()} />
            <Button label="Güvenli olanları incele" variant="primary" onClick={() => go('build')} />
          </>
        )
      }>
      <SystemPanel />
      <ScanGate>
        {scan && (
          <>
            <Card padding={6}>
              <VStack gap={4}>
                <HStack wrap="wrap" gap={3} vAlign="end">
                  <StackItem size="fill">
                    <VStack gap={1}>
                      <Text type="label" color="secondary">
                        Geri kazanılabilir alan
                      </Text>
                      <Heading level={2} type="display-1">
                        {formatBytes(scan.reclaimableBytes)}
                      </Heading>
                    </VStack>
                  </StackItem>
                  <Text type="supporting" color="secondary">
                    Eski projelerin build çıktıları ve kullanılmayan NuGet sürümleri
                  </Text>
                </HStack>
                <DriveGrid fallback={scan.drives} />
              </VStack>
            </Card>

            <Grid columns={{minWidth: 280}} gap={4}>
              {platform === 'macos' && xcode && (
                <CategoryCard
                  title="Xcode & simülatörler"
                  value={formatBytes(xcode.totalBytes)}
                  detail={`DerivedData, arşivler, ${runtimeCount} simülatör sürümü · ${formatBytes(xcode.recommendedBytes)} silinebilir`}
                  badge="Öneri"
                  variant="info"
                  cta="İncele"
                  to="xcode"
                />
              )}
              <CategoryCard
                title="Build çıktıları"
                value={formatBytes(buildBytes)}
                detail={`bin, obj, dist, build, .dart_tool · ${staleProjects} eski proje`}
                badge="Güvenli"
                variant="success"
                cta="İncele"
                to="build"
              />
              <CategoryCard
                title="node_modules"
                value={formatBytes(nodeBytes)}
                detail={`${nodeProjects} Node/Angular projesi`}
                badge="Güvenli"
                variant="success"
                cta="İncele"
                to="build"
              />
              <CategoryCard
                title="NuGet önbelleği"
                value={formatBytes(scan.nuGet.unusedBytes)}
                detail={`${formatCount(scan.nuGet.versionCount)} sürüm · ${formatCount(scan.nuGet.unusedVersionCount)} tanesi kullanılmıyor`}
                badge="Güvenli"
                variant="success"
                cta="Sürümleri gör"
                to="packages"
              />
              <CategoryCard
                title="Diğer önbellekler"
                value={formatBytes(cacheBytes)}
                detail={platform === 'macos' ? 'npm, pub, CocoaPods, SwiftPM, Homebrew · yalnızca rapor' : 'npm, pub, Gradle, Temp · yalnızca rapor'}
                badge="İncele"
                variant="warning"
                cta="Ayrıntılar"
                to="packages"
              />
              <CategoryCard
                title="Klasör düzeni"
                value={`${folderFiles} dosya`}
                detail={`Masaüstü, Belgeler ve İndirilenler · ${folderSuggestions.length} öneri · ${formatBytes(folderDeleteBytes)} silinebilir`}
                badge="Öneri"
                variant="info"
                cta="Önerileri gör"
                to="desktop"
              />
            </Grid>

            <Card padding={5}>
              <VStack gap={3}>
                <HStack hAlign="between" vAlign="center">
                  <Heading level={2}>Son işlemler</Heading>
                  <Button label="Tümü" variant="ghost" size="sm" onClick={() => go('history')} />
                </HStack>
                {history.length === 0 ? (
                  <Text type="supporting" color="secondary">
                    Henüz işlem yok.
                  </Text>
                ) : (
                  history.slice(0, 4).map(op => (
                    <HStack key={op.id} gap={3} hAlign="between">
                      <Text maxLines={1}>{op.title}</Text>
                      <Text type="supporting" color="secondary">
                        {formatBytes(op.bytes)} · {formatDateTime(op.time)}
                      </Text>
                    </HStack>
                  ))
                )}
              </VStack>
            </Card>
          </>
        )}
      </ScanGate>
    </PageFrame>
  );
}
