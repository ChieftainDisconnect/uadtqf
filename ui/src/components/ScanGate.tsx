// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
import type {ReactNode} from 'react';
import {Button} from '@astryxdesign/core/Button';
import {Card} from '@astryxdesign/core/Card';
import {EmptyState} from '@astryxdesign/core/EmptyState';
import {Icon} from '@astryxdesign/core/Icon';
import {ProgressBar} from '@astryxdesign/core/ProgressBar';
import {VStack} from '@astryxdesign/core/Stack';
import {Text} from '@astryxdesign/core/Text';
import {MagnifyingGlassIcon} from '@heroicons/react/24/outline';
import {useStore} from '../store';

const PHASE: Record<string, string> = {
  projects: 'Projeler aranıyor',
  measure: 'Klasör boyutları ölçülüyor',
  nuget: 'NuGet önbelleği inceleniyor',
  caches: 'Diğer önbellekler ölçülüyor',
  desktop: 'Masaüstü, Belgeler ve İndirilenler inceleniyor',
  xcode: 'Xcode ve simülatör verileri inceleniyor',
  done: 'Tamamlandı',
};

export function ScanProgressCard() {
  const {progress, cancelScan} = useStore();
  return (
    <Card padding={5}>
      <VStack gap={3}>
        <Text type="label">{progress ? PHASE[progress.phase] : 'Tarama başlıyor'}</Text>
        <ProgressBar label="Tarama sürüyor" isLabelHidden isIndeterminate />
        <Text type="supporting" color="secondary" maxLines={1}>
          {progress?.current ?? ' '}
          {progress && progress.projectsFound > 0 ? ` · ${progress.projectsFound}` : ''}
        </Text>
        <VStack hAlign="start">
          <Button label="İptal" variant="ghost" size="sm" onClick={cancelScan} />
        </VStack>
      </VStack>
    </Card>
  );
}

/** Shows scan progress or an empty state until a scan result exists. */
export function ScanGate({children}: {children: ReactNode}) {
  const {scan, scanning, startScan, settings} = useStore();
  if (scanning) return <ScanProgressCard />;
  if (!scan)
    return (
      <EmptyState
        title="Henüz tarama yapılmadı"
        description={
          settings?.scanRoots.length
            ? `Taranacak: ${settings.scanRoots.join(', ')}`
            : 'Önce Kurallar & ayarlar sayfasından taranacak bir klasör ekle.'
        }
        icon={<Icon icon={MagnifyingGlassIcon} size="lg" />}
        actions={<Button label="Taramayı başlat" variant="primary" onClick={() => void startScan()} />}
      />
    );
  return <>{children}</>;
}
