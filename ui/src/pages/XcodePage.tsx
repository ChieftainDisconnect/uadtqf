// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
import {memo, useMemo, useState, useTransition} from 'react';
import type {Dispatch, SetStateAction} from 'react';
import {AlertDialog} from '@astryxdesign/core/AlertDialog';
import {Banner} from '@astryxdesign/core/Banner';
import {Button} from '@astryxdesign/core/Button';
import {Card} from '@astryxdesign/core/Card';
import {EmptyState} from '@astryxdesign/core/EmptyState';
import {Grid} from '@astryxdesign/core/Grid';
import {Icon} from '@astryxdesign/core/Icon';
import {HStack, StackItem, VStack} from '@astryxdesign/core/Stack';
import {Tab, TabList} from '@astryxdesign/core/TabList';
import {Table, pixel, proportional, useTableSelection, useTableSelectionState} from '@astryxdesign/core/Table';
import type {TableColumn} from '@astryxdesign/core/Table';
import {Text} from '@astryxdesign/core/Text';
import {LockClosedIcon, SparklesIcon, TrashIcon, WrenchScrewdriverIcon} from '@heroicons/react/24/outline';
import {PageFrame} from '../components/PageFrame';
import {ScanGate} from '../components/ScanGate';
import {daysSince, formatAge, formatBytes, formatCount} from '../format';
import {TRASH, removeWording} from '../removeModes';
import {useStore} from '../store';
import type {XcodeGroup, XcodeItem, XcodeRemoveMode} from '../types';

interface Row extends Record<string, unknown> {
  id: string;
  item: XcodeItem;
}

const isSimulator = (i: XcodeItem) => i.kind !== 'dir';

function Stat({label, value, note}: {label: string; value: string; note: string}) {
  return (
    <Card padding={4}>
      <VStack gap={1}>
        <Text type="supporting" color="secondary">
          {label}
        </Text>
        <Text type="display-3" hasTabularNumbers>
          {value}
        </Text>
        <Text type="supporting" color="secondary" maxLines={1}>
          {note}
        </Text>
      </VStack>
    </Card>
  );
}

// Memoised: the table only redraws when its group or the selection changes.
const GroupTable = memo(function GroupTable({
  group,
  selectedKeys,
  setSelectedKeys,
}: {
  group: XcodeGroup;
  selectedKeys: Set<string>;
  setSelectedKeys: Dispatch<SetStateAction<Set<string>>>;
}) {
  const {openFolder} = useStore();
  const rows = useMemo<Row[]>(() => group.items.map(i => ({id: i.id, item: i})), [group]);
  const {selectionConfig} = useTableSelectionState<Row>({
    data: rows,
    idKey: 'id',
    selectedKeys,
    setSelectedKeys,
    getIsItemSelectable: r => !r.item.isLocked,
  });
  const selection = useTableSelection<Row>({...selectionConfig, getRowLabel: r => r.item.name});

  const columns = useMemo<TableColumn<Row>[]>(() => [
    {
      key: 'name',
      header: 'Öğe',
      width: proportional(3),
      renderCell: r => (
        <VStack gap={0.5}>
          <HStack gap={1} vAlign="center">
            <Text weight="semibold" maxLines={1}>
              {r.item.name}
            </Text>
            {r.item.recommended && !r.item.isLocked && <Icon icon={SparklesIcon} size="sm" color="accent" />}
          </HStack>
          <Text type="supporting" color="secondary" maxLines={1}>
            {r.item.note ? `${r.item.note} · ${r.item.detail}` : r.item.detail}
          </Text>
        </VStack>
      ),
    },
    {
      key: 'lastUsed',
      header: 'Son kullanım',
      width: pixel(150),
      renderCell: r => <Text color="secondary">{r.item.lastUsed ? formatAge(daysSince(r.item.lastUsed)) : 'Hiç'}</Text>,
    },
    {
      key: 'bytes',
      header: 'Boyut',
      width: pixel(104),
      renderCell: r => (
        <Text weight="semibold" hasTabularNumbers>
          {formatBytes(r.item.bytes)}
        </Text>
      ),
    },
    {
      key: 'actions',
      header: '',
      width: pixel(120),
      renderCell: r => (
        <HStack gap={1} hAlign="end" vAlign="center">
          {r.item.isLocked ? (
            <Icon icon={LockClosedIcon} size="sm" color="secondary" />
          ) : (
            r.item.path && <Button label="Göster" variant="ghost" size="sm" onClick={() => openFolder(r.id)} />
          )}
        </HStack>
      ),
    },
  ], [openFolder]);

  return (
    <Card padding={0}>
      <Table<Row> data={rows} columns={columns} idKey="id" density="balanced" dividers="rows" textOverflow="truncate" hasHover plugins={{selection}} />
    </Card>
  );
});

/** Xcode build leftovers, archives, device support files and simulators (macOS only). */
export function XcodePage() {
  const {scan, cleanXcode, platform} = useStore();
  const xcode = scan?.xcode ?? null;
  const groups = xcode?.groups ?? [];
  const [tab, setTab] = useState<string>('');
  const [selectedKeys, setSelectedKeys] = useState<Set<string>>(() => new Set());
  const [pending, setPending] = useState<XcodeRemoveMode | null>(null);
  // The mode being removed right now; its button spins and the others wait.
  const [busy, setBusy] = useState<XcodeRemoveMode | null>(null);
  // Selecting many rows redraws the table; a transition keeps the button responsive and shows a spinner.
  const [isPicking, startPicking] = useTransition();
  const [isClearing, startClearing] = useTransition();
  const REMOVE = removeWording(platform);

  const active = groups.find(g => g.key === tab) ?? groups[0];
  const items = groups.flatMap(g => g.items);
  // Only items still in the report and not locked can be removed.
  const chosen = items.filter(i => selectedKeys.has(i.id) && !i.isLocked);
  const chosenBytes = chosen.reduce((s, i) => s + i.bytes, 0);
  const chosenSims = chosen.filter(isSimulator).length;
  const chosenLabel = `${chosen.length} öğe · ${formatBytes(chosenBytes)}`;
  const recommended = items.filter(i => i.recommended && !i.isLocked);
  const runtimes = groups.find(g => g.key === 'runtimes');

  const simNote =
    chosenSims > 0
      ? ` Seçimdeki ${chosenSims} simülatör öğesi xcrun simctl ile kaldırılır; ${TRASH[platform].to} gitmez ve geri alınamaz.`
      : '';

  return (
    <PageFrame
      title="Xcode & simülatörler"
      description="Xcode'un ~/Library/Developer altında biriktirdikleri: eski simülatör sürümleri, simülatör cihazları, cihaz destek dosyaları, DerivedData, arşivler ve önbellekler."
      actions={
        recommended.length > 0 && (
          <Button
            label={`Önerilenleri seç · ${formatBytes(xcode?.recommendedBytes ?? 0)}`}
            icon={<Icon icon={SparklesIcon} size="sm" />}
            isLoading={isPicking}
            isDisabled={busy !== null}
            onClick={() => startPicking(() => setSelectedKeys(new Set(recommended.map(i => i.id))))}
          />
        )
      }>
      <ScanGate>
        {!xcode ? (
          <EmptyState
            icon={<Icon icon={WrenchScrewdriverIcon} />}
            title="Xcode verisi yok"
            description="Bu sayfa macOS'ta çalışır. Taramayı yeniden başlatınca Xcode ve simülatör verileri listelenir."
          />
        ) : groups.length === 0 ? (
          <EmptyState
            icon={<Icon icon={WrenchScrewdriverIcon} />}
            title={xcode.developerFolderFound ? 'Temizlenecek bir şey yok' : 'Xcode verisi bulunamadı'}
            description={
              xcode.developerFolderFound
                ? 'DerivedData, arşivler ve simülatörler boş görünüyor.'
                : '~/Library/Developer klasörü yok; Xcode bu kullanıcıda hiç açılmamış olabilir.'
            }
          />
        ) : (
          <>
            <Grid columns={{minWidth: 200}} gap={4}>
              <Stat label="Xcode'un kapladığı" value={formatBytes(xcode.totalBytes)} note={`${formatCount(items.length)} öğe`} />
              <Stat label="Silinmesi önerilen" value={formatBytes(xcode.recommendedBytes)} note={`${formatCount(recommended.length)} öğe`} />
              <Stat
                label="Simülatör sürümleri"
                value={formatCount(runtimes?.items.length ?? 0)}
                note={runtimes ? formatBytes(runtimes.bytes) : 'Liste alınamadı'}
              />
            </Grid>

            {!xcode.simctlAvailable && (
              <Banner
                status="warning"
                title="Simülatörler listelenemedi"
                description="xcrun simctl çalışmadı. Xcode kurulu değilse ya da Command Line Tools seçiliyse simülatörler görünmez: sudo xcode-select -s /Applications/Xcode.app"
              />
            )}

            <TabList value={active?.key ?? ''} onChange={setTab} hasDivider>
              {groups.map(g => (
                <Tab key={g.key} value={g.key} label={`${g.title} · ${formatBytes(g.bytes)}`} />
              ))}
            </TabList>

            {active && (
              <>
                <Text type="supporting" color="secondary">
                  {active.description}
                </Text>

                <Card padding={3} variant={chosen.length ? 'purple' : 'muted'}>
                  <HStack gap={2} wrap="wrap" vAlign="center">
                    <StackItem size="fill">
                      <Text weight={chosen.length ? 'semibold' : undefined} color={chosen.length ? undefined : 'secondary'}>
                        {chosen.length
                          ? `${chosenLabel} seçildi (tüm sekmelerde)`
                          : 'Silmek istediklerini soldaki kutulardan seç; sekmeler arasında seçim korunur. ✦ işaretliler önerilenler.'}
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
                          label="Kalıcı olarak sil"
                          variant="destructive"
                          size="sm"
                          isLoading={busy === 'delete'}
                          isDisabled={busy === 'trash'}
                          onClick={() => setPending('delete')}
                        />
                        <Button
                          label={REMOVE.trash.action}
                          variant="primary"
                          size="sm"
                          isLoading={busy === 'trash'}
                          isDisabled={busy === 'delete'}
                          icon={<Icon icon={TrashIcon} size="sm" />}
                          onClick={() => setPending('trash')}
                        />
                      </>
                    )}
                  </HStack>
                </Card>

                <GroupTable key={active.key} group={active} selectedKeys={selectedKeys} setSelectedKeys={setSelectedKeys} />
              </>
            )}

            <Text type="supporting" color="secondary">
              Silmeden önce Xcode'u ve Simulator uygulamasını kapat. Kilitli öğeler açık simülatörler ya da Xcode ile gelen sürümlerdir.
            </Text>
          </>
        )}
      </ScanGate>

      <AlertDialog
        isOpen={pending !== null}
        // The dialog stays open with a spinner until the host answers; it cannot be dismissed meanwhile.
        onOpenChange={open => !open && busy === null && setPending(null)}
        isActionLoading={busy !== null}
        title={pending ? REMOVE[pending].title(chosenLabel) : ''}
        description={
          pending
            ? `${chosen.length - chosenSims > 0 ? REMOVE[pending].description : ''}${simNote} ${chosen
                .slice(0, 3)
                .map(i => i.name)
                .join(', ')}${chosen.length > 3 ? ` ve ${chosen.length - 3} öğe daha` : ''}.`.trim()
            : ''
        }
        actionLabel={pending ? REMOVE[pending].action : ''}
        actionVariant={pending === 'delete' || chosenSims > 0 ? 'destructive' : 'primary'}
        cancelLabel="Vazgeç"
        onAction={async () => {
          const mode = pending;
          const ids = chosen.map(i => i.id);
          if (!mode || ids.length === 0 || busy) return setPending(null);
          setBusy(mode);
          const ok = await cleanXcode(ids, mode);
          setBusy(null);
          setPending(null);
          if (ok) startClearing(() => setSelectedKeys(new Set()));
        }}
      />
    </PageFrame>
  );
}
