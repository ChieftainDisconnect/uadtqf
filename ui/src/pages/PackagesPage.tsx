import {useMemo, useState} from 'react';
import {AlertDialog} from '@astryxdesign/core/AlertDialog';
import {Banner} from '@astryxdesign/core/Banner';
import {Button} from '@astryxdesign/core/Button';
import {Card} from '@astryxdesign/core/Card';
import {Grid} from '@astryxdesign/core/Grid';
import {VStack} from '@astryxdesign/core/Stack';
import {Tab, TabList} from '@astryxdesign/core/TabList';
import {Table, pixel, proportional} from '@astryxdesign/core/Table';
import type {TableColumn} from '@astryxdesign/core/Table';
import {Text} from '@astryxdesign/core/Text';
import {PageFrame} from '../components/PageFrame';
import {ScanGate} from '../components/ScanGate';
import {formatBytes, formatCount} from '../format';
import {useStore} from '../store';
import type {CacheInfo, PackageFinding} from '../types';

interface PkgRow extends Record<string, unknown> {
  id: string;
  pkg: PackageFinding;
}

interface CacheRow extends Record<string, unknown> {
  id: string;
  cache: CacheInfo;
}

function Stat({label, value, note}: {label: string; value: string; note: string}) {
  return (
    <Card padding={4}>
      <VStack gap={1}>
        <Text type="supporting" color="secondary">
          {label}
        </Text>
        <Text type="display-3">{value}</Text>
        <Text type="supporting" color="secondary" maxLines={1}>
          {note}
        </Text>
      </VStack>
    </Card>
  );
}

export function PackagesPage() {
  const {scan, settings, cleanPackages, openFolder} = useStore();
  const [tab, setTab] = useState<'nuget' | 'other'>('nuget');
  const [confirming, setConfirming] = useState(false);
  const [busy, setBusy] = useState(false);

  const nuget = scan?.nuGet;
  const pkgRows = useMemo<PkgRow[]>(
    () => (nuget?.packages ?? []).filter(p => p.unusedVersions.length > 0).map(p => ({id: p.packageId, pkg: p})),
    [nuget],
  );
  const unusedIds = pkgRows.flatMap(r => r.pkg.unusedVersions.map(v => v.id));

  const pkgColumns = useMemo<TableColumn<PkgRow>[]>(() => [
    {key: 'id', header: 'Paket', width: proportional(2), renderCell: r => <Text weight="semibold" maxLines={1}>{r.pkg.packageId}</Text>},
    {
      key: 'used',
      header: 'Kullanılan sürüm',
      width: proportional(1.4),
      renderCell: r => (
        <Text maxLines={1}>
          {r.pkg.usedVersions.length
            ? r.pkg.usedVersions.map(u => `${u.version} (${u.projectCount})`).join(', ')
            : 'Hiçbiri'}
        </Text>
      ),
    },
    {
      key: 'unused',
      header: 'Kullanılmayan sürümler',
      width: proportional(1.6),
      renderCell: r => (
        <Text color="secondary" maxLines={1}>
          {r.pkg.unusedVersions.map(v => v.version).join(', ')}
        </Text>
      ),
    },
    {key: 'bytes', header: 'Kazanç', width: pixel(104), renderCell: r => <Text weight="semibold" hasTabularNumbers>{formatBytes(r.pkg.unusedBytes)}</Text>},
  ], []);

  const cacheRows: CacheRow[] = (scan?.caches ?? []).map(c => ({id: c.key, cache: c}));
  const cacheColumns: TableColumn<CacheRow>[] = [
    {key: 'label', header: 'Önbellek', width: pixel(160), renderCell: r => <Text weight="semibold">{r.cache.label}</Text>},
    {key: 'path', header: 'Konum', width: proportional(1), renderCell: r => <Text color="secondary" maxLines={1}>{r.cache.path}</Text>},
    {key: 'bytes', header: 'Boyut', width: pixel(104), renderCell: r => <Text hasTabularNumbers>{r.cache.exists ? formatBytes(r.cache.bytes) : 'yok'}</Text>},
    {
      key: 'open',
      header: '',
      width: pixel(120),
      renderCell: r => <Button label="Klasörü aç" variant="ghost" size="sm" isDisabled={!r.cache.exists} onClick={() => openFolder(r.cache.key)} />,
    },
  ];

  return (
    <PageFrame
      title="Paket önbellekleri"
      description="Hiçbir projenin kullanmadığı paket sürümleri. Gerekirse bir sonraki restore'da yeniden iner."
      actions={
        tab === 'nuget' &&
        nuget && (
          <Button
            label={`Kullanılmayanları karantinaya al · ${formatBytes(nuget.unusedBytes)}`}
            variant="primary"
            isDisabled={unusedIds.length === 0}
            isLoading={busy}
            onClick={() => setConfirming(true)}
          />
        )
      }>
      <ScanGate>
        <TabList value={tab} onChange={v => setTab(v as 'nuget' | 'other')} hasDivider>
          <Tab value="nuget" label={`NuGet · ${formatBytes(nuget?.totalBytes ?? 0)}`} />
          <Tab value="other" label="Diğer önbellekler" />
        </TabList>

        {tab === 'nuget' && nuget && (
          <>
            {!nuget.exists ? (
              <Banner status="info" title={`NuGet önbelleği bulunamadı: ${nuget.cachePath}`} />
            ) : (
              <>
                <Grid columns={{minWidth: 200}} gap={4}>
                  <Stat label="Önbellekteki sürüm" value={formatCount(nuget.versionCount)} note={nuget.cachePath} />
                  <Stat label="Projelerde kullanılan" value={formatCount(nuget.usedVersionCount)} note={`${nuget.projectsWithAssets} projenin assets dosyasından`} />
                  <Stat label="Kullanılmayan" value={`${formatCount(nuget.unusedVersionCount)} · ${formatBytes(nuget.unusedBytes)}`} note={settings?.nuGetKeepLatest ? 'Her paketin en yeni sürümü korunur' : 'En yeni sürüm de dahil'} />
                </Grid>
                {nuget.projectsWithoutAssets > 0 && (
                  <Banner
                    status="warning"
                    title={`${nuget.projectsWithoutAssets} .NET projesinde obj/project.assets.json yok`}
                    description="Bu projelerin kullandığı paketler bilinmiyor; karantinaya alınırsa ilk restore'da yeniden iner."
                  />
                )}
                <Card padding={0}>
                  <Table<PkgRow> data={pkgRows} columns={pkgColumns} idKey="id" density="balanced" dividers="rows" textOverflow="truncate" hasHover />
                </Card>
              </>
            )}
          </>
        )}

        {tab === 'other' && (
          <>
            <Text type="supporting" color="secondary">
              Bu sürümde yalnızca boyut raporu. Temizlemek için kendi araçlarını kullan (ör. npm cache clean --force, flutter pub cache clean).
            </Text>
            <Card padding={0}>
              <Table<CacheRow> data={cacheRows} columns={cacheColumns} idKey="id" density="balanced" dividers="rows" textOverflow="truncate" />
            </Card>
          </>
        )}
      </ScanGate>

      <AlertDialog
        isOpen={confirming}
        onOpenChange={open => !open && !busy && setConfirming(false)}
        isActionLoading={busy}
        title={`${unusedIds.length} paket sürümü karantinaya taşınsın mı?`}
        description={`${formatBytes(nuget?.unusedBytes ?? 0)} boşalır. Sürümler ${settings?.quarantineDays ?? 7} gün karantinada kalır ve geri alınabilir.`}
        actionLabel="Karantinaya taşı"
        cancelLabel="Vazgeç"
        onAction={async () => {
          if (busy) return;
          setBusy(true);
          await cleanPackages(unusedIds);
          setBusy(false);
          setConfirming(false);
        }}
      />
    </PageFrame>
  );
}
