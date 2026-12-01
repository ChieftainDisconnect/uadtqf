// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
import {useState} from 'react';
import {AlertDialog} from '@astryxdesign/core/AlertDialog';
import {Badge} from '@astryxdesign/core/Badge';
import {Button} from '@astryxdesign/core/Button';
import {Card} from '@astryxdesign/core/Card';
import {Divider} from '@astryxdesign/core/Divider';
import {EmptyState} from '@astryxdesign/core/EmptyState';
import {Icon} from '@astryxdesign/core/Icon';
import {HStack, StackItem, VStack} from '@astryxdesign/core/Stack';
import {Tab, TabList} from '@astryxdesign/core/TabList';
import {Heading, Text} from '@astryxdesign/core/Text';
import {ArchiveBoxArrowDownIcon, TrashIcon} from '@heroicons/react/24/outline';
import {PageFrame} from '../components/PageFrame';
import {ScanGate} from '../components/ScanGate';
import {formatBytes} from '../format';
import {TRASH, removeWording} from '../removeModes';
import {useStore} from '../store';
import type {DesktopSuggestion, DiskRemoveMode, FolderKey, FolderReport} from '../types';

const INTRO: Record<FolderKey, string> = {
  desktop: 'Dosyalar masaüstündeki klasörlerde toplanır.',
  documents: 'Yalnızca Belgeler klasörünün en üstündeki dağınık dosyalara bakılır; kendi alt klasörlerine dokunulmaz.',
  downloads: 'Dosyalar İndirilenler içindeki klasörlerde toplanır; artık gerekmeyenler için silme önerisi çıkar.',
};

interface Pending {
  ids: string[];
  mode: 'move' | DiskRemoveMode;
}

function SuggestionCard({
  s,
  busyMode,
  isLocked,
  onApply,
  onSkip,
}: {
  s: DesktopSuggestion;
  /** The mode being applied to this card right now, if any. */
  busyMode: Pending['mode'] | null;
  /** Another operation is running; this card waits. */
  isLocked: boolean;
  onApply: (mode: Pending['mode']) => void;
  onSkip: () => void;
}) {
  const [open, setOpen] = useState(false);
  const {openFolder, platform} = useStore();
  const trashAction = removeWording(platform).trash.action;
  const isDelete = s.action === 'delete';
  return (
    <Card padding={5}>
      <VStack gap={3}>
        <HStack gap={2} wrap="wrap" vAlign="center">
          <StackItem size="fill">
            <HStack gap={2} vAlign="center">
              <Heading level={3}>{s.title}</Heading>
              <Badge label={isDelete ? 'Sil' : 'Taşı'} variant={isDelete ? 'red' : 'blue'} />
            </HStack>
          </StackItem>
          <Text type="supporting" color="secondary">
            {s.files.length} dosya · {formatBytes(s.bytes)}
          </Text>
        </HStack>
        {!isDelete && <Text type="code">→ {s.targetLabel}</Text>}
        <Text type="supporting" color="secondary">
          {s.reason}. Örn. {s.files.slice(0, 3).map(f => f.name).join(', ')}
          {s.files.length > 3 ? ` ve ${s.files.length - 3} dosya daha` : ''}
        </Text>
        {open && (
          <VStack gap={1}>
            <Divider />
            {s.files.map(f => (
              <HStack key={f.id} gap={3} vAlign="center">
                <StackItem size="fill">
                  <VStack gap={0}>
                    <Text maxLines={1}>{f.name}</Text>
                    {isDelete && f.target && (
                      <Text type="supporting" color="secondary" maxLines={1}>
                        {f.target}
                      </Text>
                    )}
                  </VStack>
                </StackItem>
                <Text type="supporting" color="secondary">
                  {formatBytes(f.bytes)}
                </Text>
                <Button label="Göster" variant="ghost" size="sm" onClick={() => openFolder(f.id)} />
              </HStack>
            ))}
          </VStack>
        )}
        <HStack gap={2} wrap="wrap">
          {isDelete ? (
            <>
              <Button
                label={trashAction}
                variant="primary"
                size="sm"
                icon={<Icon icon={TrashIcon} size="sm" />}
                isLoading={busyMode === 'trash'}
                isDisabled={isLocked && busyMode !== 'trash'}
                onClick={() => onApply('trash')}
              />
              <Button
                label="Karantinaya al"
                size="sm"
                icon={<Icon icon={ArchiveBoxArrowDownIcon} size="sm" />}
                isLoading={busyMode === 'quarantine'}
                isDisabled={isLocked && busyMode !== 'quarantine'}
                onClick={() => onApply('quarantine')}
              />
              <Button
                label="Kalıcı olarak sil"
                variant="destructive"
                size="sm"
                isLoading={busyMode === 'delete'}
                isDisabled={isLocked && busyMode !== 'delete'}
                onClick={() => onApply('delete')}
              />
            </>
          ) : (
            <Button label="Taşı" variant="primary" size="sm" isLoading={busyMode === 'move'} isDisabled={isLocked && busyMode !== 'move'} onClick={() => onApply('move')} />
          )}
          <Button label="Atla" size="sm" isDisabled={isLocked} onClick={onSkip} />
          <Button label={open ? 'Dosyaları gizle' : 'Dosyaları gör'} variant="ghost" size="sm" onClick={() => setOpen(!open)} />
        </HStack>
      </VStack>
    </Card>
  );
}

function count(list: DesktopSuggestion[]) {
  return list.reduce((n, s) => n + s.files.length, 0);
}

export function FoldersPage() {
  const {scan, settings, applyFolders, openFolder, platform} = useStore();
  const REMOVE = removeWording(platform);
  const [key, setKey] = useState<FolderKey>('desktop');
  const [skipped, setSkipped] = useState<Set<string>>(() => new Set());
  const [pending, setPending] = useState<Pending | null>(null);
  // The operation the host is working on; its buttons spin and every other action waits.
  const [busy, setBusy] = useState<Pending | null>(null);
  const busyModeOf = (id: string) => (busy?.ids.includes(id) ? busy.mode : null);

  const folders = scan?.folders ?? [];
  const report: FolderReport | undefined = folders.find(r => r.key === key) ?? folders[0];
  const visibleOf = (r: FolderReport) => r.suggestions.filter(s => !skipped.has(s.id));
  const visible = report ? visibleOf(report) : [];
  const moves = visible.filter(s => s.action === 'move');
  const deletes = visible.filter(s => s.action === 'delete');
  const deleteBytes = deletes.reduce((n, s) => n + s.bytes, 0);
  const remaining = report ? report.totalFiles - count(visible) : 0;

  const pendingList = pending ? visible.filter(s => pending.ids.includes(s.id)) : [];
  const pendingFiles = count(pendingList);
  const pendingWhat = `${pendingFiles} dosya`;
  const dialog =
    pending?.mode === 'move'
      ? {
          title: `${pendingWhat} düzenlensin mi?`,
          description: `${pendingList.map(s => s.title).join(', ')}. Dosyalar ${report?.label ?? ''} içindeki klasörlerde toplanır ve Geçmiş sayfasından geri alınabilir.`,
          action: 'Uygula',
        }
      : pending
        ? {
            title: REMOVE[pending.mode].title(pendingWhat),
            description: `${pendingList.map(s => s.title).join(', ')}. ${REMOVE[pending.mode].description}`,
            action: REMOVE[pending.mode].action,
          }
        : {title: '', description: '', action: ''};

  return (
    <PageFrame
      title="Klasör düzeni"
      description={
        report
          ? `${report.label} klasöründe ${report.totalFiles} dosya var. ${INTRO[report.key]} Son ${settings?.desktopRecentDays ?? 7} günde değişenler yerinde kalır.`
          : undefined
      }
      actions={
        report && (
          <>
            <Button label={`${report.label} klasörünü aç`} onClick={() => openFolder(report.key)} />
            <Button
              label="Tümünü düzenle"
              variant="primary"
              isDisabled={moves.length === 0 || (busy !== null && busy.ids.length < 2)}
              isLoading={busy !== null && busy.mode === 'move' && busy.ids.length > 1}
              onClick={() => setPending({ids: moves.map(s => s.id), mode: 'move'})}
            />
          </>
        )
      }>
      <ScanGate>
        <VStack gap={4}>
          <TabList value={report?.key ?? key} onChange={v => setKey(v as FolderKey)} hasDivider>
            {folders.map(r => {
              const n = visibleOf(r).length;
              return <Tab key={r.key} value={r.key} label={r.label} endContent={n ? <Badge label={String(n)} variant="orange" /> : undefined} />;
            })}
          </TabList>
          <HStack gap={5} vAlign="start">
            <StackItem size="fill">
              <VStack gap={3}>
                {visible.length === 0 && <EmptyState title={`${report?.label ?? 'Klasör'} düzenli`} description="Şu an önerilecek bir şey yok." />}
                {moves.length > 0 && <Heading level={2}>Düzenleme önerileri</Heading>}
                {moves.map(s => (
                  <SuggestionCard
                    key={s.id}
                    s={s}
                    busyMode={busyModeOf(s.id)}
                    isLocked={busy !== null}
                    onApply={mode => setPending({ids: [s.id], mode})}
                    onSkip={() => setSkipped(prev => new Set(prev).add(s.id))}
                  />
                ))}
                {deletes.length > 0 && <Heading level={2}>Silme önerileri</Heading>}
                {deletes.map(s => (
                  <SuggestionCard
                    key={s.id}
                    s={s}
                    busyMode={busyModeOf(s.id)}
                    isLocked={busy !== null}
                    onApply={mode => setPending({ids: [s.id], mode})}
                    onSkip={() => setSkipped(prev => new Set(prev).add(s.id))}
                  />
                ))}
              </VStack>
            </StackItem>
            <Card padding={5} width={300}>
              <VStack gap={4}>
                <VStack gap={2}>
                  <Heading level={3}>Sonra {report?.label.toLocaleLowerCase('tr') ?? 'klasör'}</Heading>
                  <Text type="display-3">
                    {report?.totalFiles ?? 0} → {remaining}
                  </Text>
                  <Text type="supporting" color="secondary">
                    Öneriler uygulanınca dağınık kalacak dosya sayısı. Taşınan dosyalar aynı klasörün içinde kalır.
                  </Text>
                </VStack>
                {deletes.length > 0 && (
                  <>
                    <Divider />
                    <VStack gap={2}>
                      <Heading level={3}>Silinebilir</Heading>
                      <Text type="display-3">{formatBytes(deleteBytes)}</Text>
                      <Text type="supporting" color="secondary">
                        {count(deletes)} dosya. {TRASH[platform].name} ve karantina geri alınabilir; kalıcı silme geri alınamaz.
                      </Text>
                    </VStack>
                  </>
                )}
              </VStack>
            </Card>
          </HStack>
        </VStack>
      </ScanGate>

      <AlertDialog
        isOpen={pending !== null}
        // The dialog stays open with a spinner until the host answers; it cannot be dismissed meanwhile.
        onOpenChange={open => !open && busy === null && setPending(null)}
        isActionLoading={busy !== null}
        title={dialog.title}
        description={dialog.description}
        actionLabel={dialog.action}
        actionVariant={pending?.mode === 'delete' ? 'destructive' : 'primary'}
        cancelLabel="Vazgeç"
        onAction={async () => {
          const p = pending;
          if (!p || p.ids.length === 0 || busy) return setPending(null);
          setBusy(p);
          await applyFolders(p.ids, p.mode);
          setBusy(null);
          setPending(null);
        }}
      />
    </PageFrame>
  );
}
