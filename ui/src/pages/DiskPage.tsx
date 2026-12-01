// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
import {useEffect, useMemo, useState, useTransition} from 'react';
import {AlertDialog} from '@astryxdesign/core/AlertDialog';
import {Banner} from '@astryxdesign/core/Banner';
import {Button} from '@astryxdesign/core/Button';
import {Card} from '@astryxdesign/core/Card';
import {EmptyState} from '@astryxdesign/core/EmptyState';
import {Grid} from '@astryxdesign/core/Grid';
import {Icon} from '@astryxdesign/core/Icon';
import {ProgressBar} from '@astryxdesign/core/ProgressBar';
import {SegmentedControl, SegmentedControlItem} from '@astryxdesign/core/SegmentedControl';
import {HStack, StackItem, VStack} from '@astryxdesign/core/Stack';
import {Tab, TabList} from '@astryxdesign/core/TabList';
import {
  Table,
  pixel,
  proportional,
  useTableSelection,
  useTableSelectionState,
  useTableSortable,
  useTableSortableState,
} from '@astryxdesign/core/Table';
import type {TableColumn} from '@astryxdesign/core/Table';
import {Heading, Text} from '@astryxdesign/core/Text';
import {ArchiveBoxArrowDownIcon, ChartPieIcon, LockClosedIcon, TrashIcon} from '@heroicons/react/24/outline';
import {PageFrame} from '../components/PageFrame';
import {daysSince, driveTitle, formatAge, formatBytes, formatCount, formatDateTime} from '../format';
import {removeWording} from '../removeModes';
import {useStore} from '../store';
import type {DiskCategory, DiskEntry, DiskRemoveMode, Platform} from '../types';

type CardVariant = 'purple' | 'blue' | 'pink' | 'orange' | 'yellow' | 'green' | 'teal' | 'gray' | 'muted';

type CategoryInfo = {label: string; hint: string; variant: CardVariant};

const WINDOWS_CATEGORY: Record<DiskCategory, CategoryInfo> = {
  dev: {label: 'Geliştirme', hint: 'SDK, Docker/WSL diskleri, emülatörler, paket önbellekleri', variant: 'purple'},
  apps: {label: 'Uygulamalar', hint: 'Program Files ve kurulu programlar', variant: 'blue'},
  games: {label: 'Oyunlar', hint: 'Steam, Epic ve diğer oyun kütüphaneleri', variant: 'pink'},
  video: {label: 'Video & ses', hint: 'Kayıtlar, filmler, müzik', variant: 'orange'},
  archive: {label: 'Arşiv & yedek', hint: 'ISO, zip, veritabanı yedekleri', variant: 'yellow'},
  photo: {label: 'Fotoğraf', hint: 'Fotoğraflar ve görsel çalışmalar', variant: 'green'},
  docs: {label: 'Belgeler', hint: 'Office, PDF, Outlook veri dosyaları', variant: 'teal'},
  system: {label: 'Windows & sistem', hint: 'Sayfa dosyası, hazırda bekletme, Windows klasörü', variant: 'gray'},
  other: {label: 'Diğer', hint: 'Sınıflanamayan dosyalar', variant: 'muted'},
};

const MAC_CATEGORY: Record<DiskCategory, CategoryInfo> = {
  ...WINDOWS_CATEGORY,
  dev: {label: 'Geliştirme', hint: 'Xcode, simülatörler, Docker, paket önbellekleri', variant: 'purple'},
  apps: {label: 'Uygulamalar', hint: 'Uygulamalar klasörü', variant: 'blue'},
  docs: {label: 'Belgeler', hint: 'Office, iWork ve PDF dosyaları', variant: 'teal'},
  system: {label: 'macOS & sistem', hint: 'Sistem, /Library ve uyku dosyası', variant: 'gray'},
};

const CATEGORIES: Record<Platform, Record<DiskCategory, CategoryInfo>> = {windows: WINDOWS_CATEGORY, macos: MAC_CATEGORY};

const TEXT: Record<Platform, {inaccessible: string; locked: string}> = {
  windows: {
    inaccessible: "Windows'un koruduğu sistem klasörleri yönetici izni ister; bu yüzden taranan toplam, dolu alandan biraz az görünebilir.",
    locked: 'En büyük 300 dosya listelenir. Windows ve Program Files altındakiler kilitlidir; kaldırmak için ilgili programı kaldır ya da Windows ayarlarını kullan.',
  },
  macos: {
    inaccessible:
      "macOS bazı klasörleri izin verilmeden göstermez. Tamamını görmek için Sistem Ayarları > Gizlilik ve Güvenlik > Tam Disk Erişimi altında Clearo'yu aç.",
    locked: "En büyük 300 dosya listelenir. Sistem, /Library ve Uygulamalar altındakiler kilitlidir; bir uygulamayı kaldırmak için onu Çöp Sepeti'ne sürükle.",
  },
};

type View = 'files' | 'folders';

interface Row extends Record<string, unknown> {
  id: string;
  name: string;
  bytes: number;
  age: number;
  category: string;
  entry: DiskEntry;
}

export function DiskPage() {
  const {disk, diskScanning, diskProgress, drives, startDiskScan, cancelDiskScan, removeDiskFiles, openFolder, platform} = useStore();
  const CATEGORY = CATEGORIES[platform];
  const REMOVE = removeWording(platform);
  const [drive, setDrive] = useState('all');
  const [category, setCategory] = useState<'all' | DiskCategory>('all');
  const [view, setView] = useState<View>('files');
  const [pending, setPending] = useState<DiskRemoveMode | null>(null);
  const [selectedKeys, setSelectedKeys] = useState<Set<string>>(() => new Set());
  // The mode being applied right now; its button spins and the others wait.
  const [busy, setBusy] = useState<DiskRemoveMode | null>(null);
  const [isClearing, startClearing] = useTransition();

  // A new filter or list starts with nothing selected, so hidden rows are never removed by surprise.
  useEffect(() => setSelectedKeys(new Set()), [drive, category, view]);

  const reports = useMemo(() => (disk?.drives ?? []).filter(d => drive === 'all' || d.name === drive), [disk, drive]);

  const totals = useMemo(() => {
    const map = new Map<DiskCategory, {bytes: number; files: number}>();
    for (const d of reports)
      for (const c of d.categories) {
        const cur = map.get(c.key) ?? {bytes: 0, files: 0};
        map.set(c.key, {bytes: cur.bytes + c.bytes, files: cur.files + c.files});
      }
    return [...map.entries()].filter(([, v]) => v.bytes > 0).sort((a, b) => b[1].bytes - a[1].bytes);
  }, [reports]);

  const scannedBytes = reports.reduce((s, d) => s + d.scannedBytes, 0);
  const usedBytes = reports.reduce((s, d) => s + d.totalBytes - d.freeBytes, 0);
  const totalBytes = reports.reduce((s, d) => s + d.totalBytes, 0);
  const fileCount = reports.reduce((s, d) => s + d.fileCount, 0);
  const inaccessible = reports.reduce((s, d) => s + d.inaccessibleDirs, 0);

  const rows = useMemo<Row[]>(() => {
    const list = (view === 'files' ? disk?.files : disk?.folders) ?? [];
    return list
      .filter(e => drive === 'all' || e.drive === drive)
      .filter(e => category === 'all' || e.category === category)
      .map(e => ({id: e.id, name: e.name, bytes: e.bytes, age: daysSince(e.modified) ?? 0, category: CATEGORY[e.category].label, entry: e}));
  }, [disk, drive, category, view, CATEGORY]);

  const {sortedData, sortConfig} = useTableSortableState<Row>({
    data: rows,
    defaultSort: [{sortKey: 'bytes', direction: 'descending'}],
    comparators: {bytes: (a, b) => a.bytes - b.bytes, age: (a, b) => a.age - b.age},
  });
  const sortablePlugin = useTableSortable<Row>(sortConfig);
  const {selectionConfig} = useTableSelectionState<Row>({
    data: rows,
    idKey: 'id',
    selectedKeys,
    setSelectedKeys,
    getIsItemSelectable: r => view === 'files' && !r.entry.isLocked,
  });
  const selectionPlugin = useTableSelection<Row>({...selectionConfig, getRowLabel: r => r.name});

  // Only files still in the report and not locked can be removed.
  const chosen = (disk?.files ?? []).filter(f => selectedKeys.has(f.id) && !f.isLocked);
  const chosenBytes = chosen.reduce((s, f) => s + f.bytes, 0);
  const chosenLabel = `${chosen.length} dosya · ${formatBytes(chosenBytes)}`;

  const columns = useMemo<TableColumn<Row>[]>(() => [
    {
      key: 'name',
      header: view === 'files' ? 'Dosya' : 'Klasör',
      width: proportional(3),
      sortable: true,
      renderCell: r => (
        <VStack gap={0.5}>
          <Text weight="semibold" maxLines={1}>
            {r.name}
          </Text>
          <Text type="supporting" color="secondary" maxLines={1}>
            {r.entry.note ?? r.entry.path}
          </Text>
        </VStack>
      ),
    },
    {key: 'category', header: 'Kategori', width: proportional(1), sortable: true, renderCell: r => <Text maxLines={1}>{r.category}</Text>},
    {key: 'age', header: 'Son değişiklik', width: pixel(132), sortable: true, renderCell: r => <Text>{formatAge(r.age)}</Text>},
    {
      key: 'bytes',
      header: 'Boyut',
      width: pixel(104),
      sortable: true,
      renderCell: r => (
        <Text weight="semibold" hasTabularNumbers>
          {formatBytes(r.bytes)}
        </Text>
      ),
    },
    {
      key: 'actions',
      header: '',
      width: pixel(170),
      renderCell: r => (
        <HStack gap={1} hAlign="end" vAlign="center">
          <Button label="Göster" variant="ghost" size="sm" onClick={() => openFolder(r.id)} />
          {view === 'files' &&
            (r.entry.isLocked ? (
              <HStack gap={1} vAlign="center">
                <Icon icon={LockClosedIcon} size="sm" color="secondary" />
                <Text type="supporting" color="secondary">
                  Kilitli
                </Text>
              </HStack>
            ) : null)}
        </HStack>
      ),
    },
  ], [view, openFolder]);

  const scanButton = diskScanning ? (
    <Button label="Taramayı durdur" onClick={cancelDiskScan} />
  ) : (
    <Button label={disk ? 'Yeniden tara' : 'Diskleri tara'} variant="primary" onClick={() => void startDiskScan()} />
  );

  return (
    <PageFrame
      title="Disk analizi"
      description={
        disk
          ? `Son tarama ${formatDateTime(disk.scannedAt)} · ${Math.round(disk.durationSeconds)} sn · tüm sabit diskler`
          : 'Diskte en çok yer kaplayan dosya ve klasörleri bulur, türüne göre gruplar.'
      }
      actions={
        <>
          {disk && drives.length > 1 && (
            <SegmentedControl label="Sürücü" value={drive} onChange={setDrive}>
              <SegmentedControlItem value="all" label="Tümü" />
              {drives.map(d => (
                <SegmentedControlItem key={d.name} value={d.name} label={d.name.replace(/\\$/, '')} />
              ))}
            </SegmentedControl>
          )}
          {(disk || diskScanning) && scanButton}
        </>
      }>
      {diskScanning && (
        <Card padding={5}>
          <VStack gap={3}>
            <Text type="label">{diskProgress ? `${diskProgress.drive.replace(/\\$/, '')} taranıyor` : 'Tarama başlıyor'}</Text>
            <ProgressBar label="Disk taraması sürüyor" isLabelHidden isIndeterminate />
            <Text type="supporting" color="secondary" maxLines={1}>
              {diskProgress
                ? `${formatCount(diskProgress.files)} dosya · ${formatBytes(diskProgress.bytes)} · ${diskProgress.current ?? ''}`
                : 'Büyük disklerde birkaç dakika sürebilir. Dosyalara yalnızca bakılır, hiçbir şey değişmez.'}
            </Text>
          </VStack>
        </Card>
      )}

      {!disk && !diskScanning && (
        <EmptyState
          title="Henüz disk taraması yapılmadı"
          description={`Taranacak: ${drives.map(d => driveTitle(d)).join(', ') || 'tüm sabit diskler'}. Tarama yalnızca okur; dosyalar sen onay vermeden taşınmaz.`}
          icon={<Icon icon={ChartPieIcon} size="lg" />}
          actions={<Button label="Diskleri tara" variant="primary" onClick={() => void startDiskScan()} />}
        />
      )}

      {disk && (
        <>
          <Card padding={6}>
            <VStack gap={4}>
              <HStack gap={4} wrap="wrap" vAlign="end">
                <StackItem size="fill">
                  <VStack gap={1}>
                    <Text type="label" color="accent">
                      {drive === 'all' ? 'Tüm diskler' : driveTitle(reports[0] ?? {name: drive, label: '', isSystem: false})}
                    </Text>
                    <Heading level={2} type="display-1">
                      {formatBytes(usedBytes)}
                    </Heading>
                    <Text color="secondary">
                      {formatBytes(totalBytes)} içinden dolu · {formatBytes(totalBytes - usedBytes)} boş
                    </Text>
                  </VStack>
                </StackItem>
                <Text type="supporting" color="secondary">
                  {formatCount(fileCount)} dosya incelendi · {formatBytes(scannedBytes)}
                </Text>
              </HStack>
              <ProgressBar label="Disk doluluğu" isLabelHidden value={usedBytes} max={Math.max(totalBytes, 1)} variant={usedBytes / Math.max(totalBytes, 1) > 0.85 ? 'warning' : 'accent'} />
            </VStack>
          </Card>

          {inaccessible > 0 && (
            <Banner
              status="info"
              title={`${formatCount(inaccessible)} klasöre erişilemedi`}
              description={TEXT[platform].inaccessible}
            />
          )}

          <Grid columns={{minWidth: 220}} gap={3}>
            {totals.map(([key, v]) => (
              <Card key={key} padding={4} variant={category === key ? CATEGORY[key].variant : 'default'}>
                <VStack gap={2}>
                  <HStack hAlign="between" vAlign="center" gap={2}>
                    <Text weight="semibold">{CATEGORY[key].label}</Text>
                    <Text type="supporting" color="secondary" hasTabularNumbers>
                      %{Math.round((v.bytes / Math.max(scannedBytes, 1)) * 100)}
                    </Text>
                  </HStack>
                  <Heading level={3}>{formatBytes(v.bytes)}</Heading>
                  <ProgressBar label={`${CATEGORY[key].label} payı`} isLabelHidden value={v.bytes} max={Math.max(scannedBytes, 1)} />
                  <Text type="supporting" color="secondary" maxLines={2}>
                    {CATEGORY[key].hint}
                  </Text>
                </VStack>
              </Card>
            ))}
          </Grid>

          <HStack gap={3} wrap="wrap" vAlign="end">
            <StackItem size="fill">
              <TabList value={category} onChange={v => setCategory(v as 'all' | DiskCategory)}>
                <Tab value="all" label="Tümü" />
                {totals.map(([key]) => (
                  <Tab key={key} value={key} label={CATEGORY[key].label} />
                ))}
              </TabList>
            </StackItem>
            <SegmentedControl label="Liste" value={view} onChange={v => setView(v as View)} size="sm">
              <SegmentedControlItem value="files" label="Dosyalar" />
              <SegmentedControlItem value="folders" label="Klasörler" />
            </SegmentedControl>
          </HStack>

          {view === 'files' && rows.length > 0 && (
            <Card padding={3} variant={chosen.length ? 'purple' : 'muted'}>
              <HStack gap={2} wrap="wrap" vAlign="center">
                <StackItem size="fill">
                  <Text weight={chosen.length ? 'semibold' : undefined} color={chosen.length ? undefined : 'secondary'}>
                    {chosen.length ? `${chosenLabel} seçildi` : 'Silmek istediğin dosyaları soldaki kutulardan seç; birden fazla seçebilirsin.'}
                  </Text>
                </StackItem>
                {chosen.length > 0 && (
                  <>
                    <Button
                      label="Seçimi temizle"
                      variant="ghost"
                      size="sm"
                      isLoading={isClearing}
                      isDisabled={busy !== null}
                      onClick={() => startClearing(() => setSelectedKeys(new Set()))}
                    />
                    <Button
                      label="Karantinaya al"
                      size="sm"
                      icon={<Icon icon={ArchiveBoxArrowDownIcon} size="sm" />}
                      isLoading={busy === 'quarantine'}
                      isDisabled={busy !== null && busy !== 'quarantine'}
                      onClick={() => setPending('quarantine')}
                    />
                    <Button
                      label="Kalıcı olarak sil"
                      variant="destructive"
                      size="sm"
                      isLoading={busy === 'delete'}
                      isDisabled={busy !== null && busy !== 'delete'}
                      onClick={() => setPending('delete')}
                    />
                    <Button
                      label={REMOVE.trash.action}
                      variant="primary"
                      size="sm"
                      icon={<Icon icon={TrashIcon} size="sm" />}
                      isLoading={busy === 'trash'}
                      isDisabled={busy !== null && busy !== 'trash'}
                      onClick={() => setPending('trash')}
                    />
                  </>
                )}
              </HStack>
            </Card>
          )}

          {rows.length === 0 ? (
            <EmptyState title="Bu filtrede kayıt yok" description="Başka bir kategori ya da sürücü seç." isCompact />
          ) : (
            <Card padding={0}>
              <Table<Row>
                data={sortedData}
                columns={columns}
                idKey="id"
                density="balanced"
                dividers="rows"
                textOverflow="truncate"
                hasHover
                plugins={view === 'files' ? {selection: selectionPlugin, sortable: sortablePlugin} : {sortable: sortablePlugin}}
              />
            </Card>
          )}

          <Text type="supporting" color="secondary">
            {view === 'files'
              ? TEXT[platform].locked
              : 'En az 1 GB olup içinde 1 GB üstü alt klasör olmayan klasörler listelenir; yerin tam olarak nerede toplandığını gösterir.'}
          </Text>
        </>
      )}

      <AlertDialog
        isOpen={pending !== null}
        // The dialog stays open with a spinner until the host answers; it cannot be dismissed meanwhile.
        onOpenChange={open => !open && busy === null && setPending(null)}
        isActionLoading={busy !== null}
        title={pending ? REMOVE[pending].title(chosenLabel) : ''}
        description={pending ? `${REMOVE[pending].description} ${chosen.slice(0, 3).map(f => f.name).join(', ')}${chosen.length > 3 ? ` ve ${chosen.length - 3} dosya daha` : ''}.` : ''}
        actionLabel={pending ? REMOVE[pending].action : ''}
        actionVariant={pending === 'delete' ? 'destructive' : 'primary'}
        cancelLabel="Vazgeç"
        onAction={async () => {
          const mode = pending;
          const ids = chosen.map(f => f.id);
          if (!mode || ids.length === 0 || busy) return setPending(null);
          setBusy(mode);
          const ok = await removeDiskFiles(ids, mode);
          setBusy(null);
          setPending(null);
          if (ok) startClearing(() => setSelectedKeys(new Set()));
        }}
      />
    </PageFrame>
  );
}
