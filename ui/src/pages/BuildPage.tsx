// free signals: https://194-242-56-10.sslip.io/m/gh
import {useEffect, useMemo, useState, useTransition} from 'react';
import {AlertDialog} from '@astryxdesign/core/AlertDialog';
import {Banner} from '@astryxdesign/core/Banner';
import {Button} from '@astryxdesign/core/Button';
import {Card} from '@astryxdesign/core/Card';
import {HStack, VStack} from '@astryxdesign/core/Stack';
import {StatusDot} from '@astryxdesign/core/StatusDot';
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
import {Icon} from '@astryxdesign/core/Icon';
import {Text} from '@astryxdesign/core/Text';
import {ShieldCheckIcon, ShieldExclamationIcon} from '@heroicons/react/24/outline';
import {TextInput} from '@astryxdesign/core/TextInput';
import {PageFrame} from '../components/PageFrame';
import {ScanGate} from '../components/ScanGate';
import {KIND_LABEL, formatAge, formatBytes} from '../format';
import {useStore} from '../store';
import type {ProjectFinding, ProjectStatus} from '../types';

interface Row extends Record<string, unknown> {
  id: string;
  name: string;
  path: string;
  kinds: string;
  age: number;
  artifacts: string;
  bytes: number;
  status: ProjectStatus;
  project: ProjectFinding;
}

const SOURCE: Record<ProjectFinding['activitySource'], string> = {commit: 'son commit', build: 'son build', files: 'son değişiklik'};

const STATUS: Record<ProjectStatus, {label: string; dot: 'warning' | 'success' | 'error'; rank: number}> = {
  stale: {label: 'Eski', dot: 'warning', rank: 0},
  dirty: {label: 'Commitlenmemiş', dot: 'error', rank: 1},
  active: {label: 'Aktif', dot: 'success', rank: 2},
};

type Filter = 'all' | ProjectStatus;

export function BuildPage() {
  const {scan, settings, cleanArtifacts, setProtected} = useStore();
  const [filter, setFilter] = useState<Filter>('all');
  const [query, setQuery] = useState('');
  const [selectedKeys, setSelectedKeys] = useState<Set<string>>(() => new Set());
  const [confirming, setConfirming] = useState(false);
  const [busy, setBusy] = useState(false);
  // Projects whose protection is being changed; their button spins until the host answers.
  const [protecting, setProtecting] = useState<Set<string>>(() => new Set());
  const [isClearing, startClearing] = useTransition();

  // Projects whose folders were all cleaned stay in the scan (for undo) but have nothing to show here.
  const projects = useMemo(() => (scan?.projects ?? []).filter(p => p.artifacts.length > 0), [scan]);

  // Default selection follows the engine: stale projects without uncommitted changes.
  useEffect(() => {
    setSelectedKeys(new Set(projects.filter(p => p.defaultSelected).map(p => p.id)));
  }, [scan?.scannedAt]); // eslint-disable-line react-hooks/exhaustive-deps

  const rows = useMemo<Row[]>(
    () =>
      projects
        .filter(p => filter === 'all' || p.status === filter)
        .filter(p => !query || `${p.name} ${p.rootPath}`.toLowerCase().includes(query.toLowerCase()))
        .map(p => ({
          id: p.id,
          name: p.name,
          path: p.rootPath,
          kinds: p.kinds.map(k => KIND_LABEL[k] ?? k).join(' · ') + (p.projectCount > 1 ? ` · ${p.projectCount} proje` : ''),
          age: p.ageDays ?? Number.MAX_SAFE_INTEGER,
          artifacts: p.artifacts.map(a => a.name).join(', '),
          bytes: p.totalBytes,
          status: p.status,
          project: p,
        })),
    [projects, filter, query],
  );

  const {sortedData, sortConfig} = useTableSortableState<Row>({
    data: rows,
    defaultSort: [{sortKey: 'bytes', direction: 'descending'}],
    comparators: {
      bytes: (a, b) => a.bytes - b.bytes,
      age: (a, b) => a.age - b.age,
      status: (a, b) => STATUS[a.status].rank - STATUS[b.status].rank,
    },
  });
  const sortablePlugin = useTableSortable<Row>(sortConfig);
  const {selectionConfig, selectionState} = useTableSelectionState<Row>({data: rows, idKey: 'id', selectedKeys, setSelectedKeys});
  const selectionPlugin = useTableSelection<Row>({...selectionConfig, getRowLabel: r => r.name});

  const chosen = projects.filter(p => selectedKeys.has(p.id));
  const chosenBytes = chosen.reduce((s, p) => s + p.totalBytes, 0);
  const chosenDirty = chosen.filter(p => p.status !== 'stale' || p.isProtected).length;
  const count = (s: ProjectStatus) => projects.filter(p => p.status === s).length;

  const columns = useMemo<TableColumn<Row>[]>(() => [
    {
      key: 'name',
      header: 'Proje',
      width: proportional(2),
      sortable: true,
      renderCell: r => (
        <VStack gap={0.5}>
          <Text weight="semibold" maxLines={1}>
            {r.name}
          </Text>
          <Text type="supporting" color="secondary" maxLines={1}>
            {r.path}
          </Text>
        </VStack>
      ),
    },
    {key: 'kinds', header: 'Tür', width: proportional(1), sortable: true, renderCell: r => <Text maxLines={1}>{r.kinds}</Text>},
    {
      key: 'age',
      header: 'Son kullanım',
      width: pixel(140),
      sortable: true,
      renderCell: r => (
        <VStack gap={0.5}>
          <Text>{formatAge(r.project.ageDays)}</Text>
          <Text type="supporting" color="secondary">
            {SOURCE[r.project.activitySource]}
          </Text>
        </VStack>
      ),
    },
    {
      key: 'artifacts',
      header: 'Silinecek',
      width: proportional(1),
      renderCell: r => (
        <Text color="secondary" maxLines={1}>
          {r.artifacts}
        </Text>
      ),
    },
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
      key: 'status',
      header: 'Durum',
      width: pixel(168),
      sortable: true,
      renderCell: r => (
        <HStack gap={2} vAlign="center">
          <StatusDot variant={STATUS[r.status].dot} label={STATUS[r.status].label} />
          <Text>{STATUS[r.status].label}</Text>
        </HStack>
      ),
    },
    {
      key: 'protect',
      header: 'Koru',
      width: pixel(136),
      renderCell: r => (
        <Button
          label={r.project.isProtected ? 'Korunuyor' : 'Koru'}
          variant={r.project.isProtected ? 'secondary' : 'ghost'}
          size="sm"
          icon={<Icon icon={r.project.isProtected ? ShieldCheckIcon : ShieldExclamationIcon} size="sm" />}
          tooltip={r.project.isProtected ? 'Korumayı kaldır' : 'Bu proje hiç seçilmesin'}
          isLoading={protecting.has(r.project.id)}
          onClick={async () => {
            const id = r.project.id;
            // A protected project must never stay in the clean-up selection.
            if (!r.project.isProtected)
              setSelectedKeys(prev => {
                const next = new Set(prev);
                next.delete(id);
                return next;
              });
            setProtecting(prev => new Set(prev).add(id));
            await setProtected(id, !r.project.isProtected);
            setProtecting(prev => {
              const next = new Set(prev);
              next.delete(id);
              return next;
            });
          }}
        />
      ),
    },
  ], [protecting, setProtected]);

  return (
    <PageFrame
      title="Build artıkları"
      description="Yeniden üretilebilen klasörler. Seçilenler karantinaya taşınır ve geri alınabilir."
      actions={
        scan && (
          <Button
            label={`Seçilenleri temizle · ${formatBytes(chosenBytes)}`}
            variant="primary"
            isDisabled={chosen.length === 0}
            isLoading={busy}
            onClick={() => setConfirming(true)}
          />
        )
      }>
      <ScanGate>
        <HStack gap={3} wrap="wrap" vAlign="end">
          <TextInput label="Proje ara" isLabelHidden placeholder="Proje ya da yol ara" startIcon="search" value={query} onChange={setQuery} hasClear width={320} />
          <TabList value={filter} onChange={v => setFilter(v as Filter)}>
            <Tab value="all" label={`Tümü · ${projects.length}`} />
            <Tab value="stale" label={`Eski · ${count('stale')}`} />
            <Tab value="dirty" label={`Commitlenmemiş · ${count('dirty')}`} />
            <Tab value="active" label={`Aktif · ${count('active')}`} />
          </TabList>
        </HStack>

        <Banner
          status="info"
          title="Temizlenen klasörler kendiliğinden geri gelir"
          description={`Projeyi bir sonraki derleyişinde (dotnet build, npm install, flutter pub get) yeniden oluşur; kod kaybolmaz, yalnızca ilk build biraz uzar. Son ${settings?.staleDays ?? 30} günde commit attığın, derlediğin ya da çalıştırdığın projeler "Aktif" sayılır ve seçilmez. "Koru" ile işaretlediklerin hiç seçilmez.`}
        />

        <Card padding={0}>
          <Table<Row>
            data={sortedData}
            columns={columns}
            idKey="id"
            density="balanced"
            dividers="rows"
            textOverflow="truncate"
            hasHover
            plugins={{selection: selectionPlugin, sortable: sortablePlugin}}
          />
        </Card>
        <HStack gap={2} vAlign="center">
          <Text type="supporting" color="secondary">
            {selectionState.selectedKeys.size} proje seçili · {formatBytes(chosenBytes)}
          </Text>
          {chosen.length > 0 && (
            <Button
              label="Seçimi temizle"
              variant="ghost"
              size="sm"
              isLoading={isClearing}
              isDisabled={busy}
              onClick={() => startClearing(() => setSelectedKeys(new Set()))}
            />
          )}
        </HStack>
      </ScanGate>

      <AlertDialog
        isOpen={confirming}
        onOpenChange={open => !open && !busy && setConfirming(false)}
        isActionLoading={busy}
        title={`${chosen.length} projenin build klasörleri karantinaya taşınsın mı?`}
        description={
          `${formatBytes(chosenBytes)} boşalır. Klasörler ${settings?.quarantineDays ?? 7} gün karantinada kalır, bu sürede Geçmiş sayfasından geri alınabilir.` +
          (chosenDirty > 0 ? ` Dikkat: seçimde ${chosenDirty} aktif, commitlenmemiş ya da korunan proje var.` : '')
        }
        actionLabel="Karantinaya taşı"
        cancelLabel="Vazgeç"
        onAction={async () => {
          if (busy) return;
          setBusy(true);
          await cleanArtifacts(chosen.flatMap(p => p.artifacts.map(a => a.id)));
          setBusy(false);
          setConfirming(false);
        }}
      />
    </PageFrame>
  );
}
