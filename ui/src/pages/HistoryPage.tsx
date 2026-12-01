import {useMemo, useState} from 'react';
import {Badge} from '@astryxdesign/core/Badge';
import {Button} from '@astryxdesign/core/Button';
import {Card} from '@astryxdesign/core/Card';
import {EmptyState} from '@astryxdesign/core/EmptyState';
import {Grid} from '@astryxdesign/core/Grid';
import {VStack} from '@astryxdesign/core/Stack';
import {Table, pixel, proportional} from '@astryxdesign/core/Table';
import {TRASH} from '../removeModes';
import type {TableColumn} from '@astryxdesign/core/Table';
import {Text} from '@astryxdesign/core/Text';
import {PageFrame} from '../components/PageFrame';
import {daysUntil, formatBytes, formatDateTime} from '../format';
import {useStore} from '../store';
import type {Operation} from '../types';

interface Row extends Record<string, unknown> {
  id: string;
  op: Operation;
}

const STATE: Record<Operation['state'], {label: string; variant: 'neutral' | 'success' | 'warning' | 'error'}> = {
  active: {label: 'Uygulandı', variant: 'success'},
  undone: {label: 'Geri alındı', variant: 'neutral'},
  partial: {label: 'Kısmen geri alındı', variant: 'warning'},
  purged: {label: 'Kalıcı silindi', variant: 'neutral'},
  failed: {label: 'Başarısız', variant: 'error'},
};

const MODE: Record<Operation['mode'], string> = {quarantine: 'Karantina', move: 'Hedef klasörler', trash: 'Çöp Kutusu', delete: 'Kalıcı silindi'};

function canUndo(op: Operation) {
  if (op.state !== 'active' && op.state !== 'partial') return false;
  if (op.mode === 'move') return true;
  if (op.mode === 'trash' || op.mode === 'delete') return false;
  const left = daysUntil(op.expiresAt);
  return left !== null && left > 0;
}

export function HistoryPage() {
  const {history, undo, platform} = useStore();
  const where = (mode: Operation['mode']) => (mode === 'trash' ? TRASH[platform].name : MODE[mode]);
  const month = new Date().toISOString().slice(0, 7);
  const monthBytes = history.filter(o => o.time.startsWith(month) && o.state !== 'undone' && o.state !== 'failed').reduce((s, o) => s + o.bytes, 0);
  const undoable = history.filter(canUndo);
  const quarantined = history
    .filter(o => o.mode === 'quarantine' && (o.state === 'active' || o.state === 'partial'))
    .reduce((s, o) => s + o.items.filter(i => !i.restored).reduce((t, i) => t + i.bytes, 0), 0);

  // The operation being undone; its button spins and the others wait.
  const [undoing, setUndoing] = useState<string | null>(null);
  const rows = useMemo<Row[]>(() => history.map(op => ({id: op.id, op})), [history]);
  const columns = useMemo<TableColumn<Row>[]>(() => [
    {key: 'time', header: 'Tarih', width: pixel(132), renderCell: r => <Text>{formatDateTime(r.op.time)}</Text>},
    {
      key: 'title',
      header: 'İşlem',
      width: proportional(2),
      renderCell: r => (
        <VStack gap={0.5}>
          <Text weight="semibold" maxLines={1}>
            {r.op.title}
          </Text>
          <Text type="supporting" color="secondary" maxLines={1}>
            {r.op.detail || '—'}
            {r.op.errors.length ? ` · ${r.op.errors.length} uyarı` : ''}
          </Text>
        </VStack>
      ),
    },
    {key: 'bytes', header: 'Boyut', width: pixel(104), renderCell: r => <Text hasTabularNumbers>{formatBytes(r.op.bytes)}</Text>},
    {key: 'mode', header: 'Nereye', width: proportional(1), renderCell: r => <Text color="secondary">{where(r.op.mode)}</Text>},
    {key: 'state', header: 'Durum', width: pixel(160), renderCell: r => <Badge label={STATE[r.op.state].label} variant={STATE[r.op.state].variant} />},
    {
      key: 'undo',
      header: 'Geri alma',
      width: pixel(150),
      renderCell: r => {
        if (!canUndo(r.op)) return <Text type="supporting" color="secondary">—</Text>;
        const left = daysUntil(r.op.expiresAt);
        return (
          <Button
            label={r.op.mode === 'move' ? 'Geri al' : `Geri al · ${left} gün`}
            size="sm"
            isLoading={undoing === r.op.id}
            isDisabled={undoing !== null && undoing !== r.op.id}
            onClick={async () => {
              setUndoing(r.op.id);
              await undo(r.op.id);
              setUndoing(null);
            }}
          />
        );
      },
    },
  ], [undoing, undo, platform]); // eslint-disable-line react-hooks/exhaustive-deps

  return (
    <PageFrame title="Geçmiş & geri al" description="Her işlem kayıt altında. Taşıma ve karantina işlemleri geri alınabilir.">
      <Grid columns={{minWidth: 200}} gap={4}>
        <Card padding={4}>
          <VStack gap={1}>
            <Text type="supporting" color="secondary">Bu ay kazanılan</Text>
            <Text type="display-3">{formatBytes(monthBytes)}</Text>
          </VStack>
        </Card>
        <Card padding={4}>
          <VStack gap={1}>
            <Text type="supporting" color="secondary">Geri alınabilir işlem</Text>
            <Text type="display-3">{undoable.length}</Text>
          </VStack>
        </Card>
        <Card padding={4}>
          <VStack gap={1}>
            <Text type="supporting" color="secondary">Karantinada</Text>
            <Text type="display-3">{formatBytes(quarantined)}</Text>
          </VStack>
        </Card>
      </Grid>
      {rows.length === 0 ? (
        <EmptyState title="Henüz işlem yok" description="Temizlik ve taşıma işlemleri burada listelenir." />
      ) : (
        <Card padding={0}>
          <Table<Row> data={rows} columns={columns} idKey="id" density="balanced" dividers="rows" textOverflow="truncate" hasHover />
        </Card>
      )}
      <Text type="supporting" color="secondary">
        Karantina, öğeleri aynı sürücüdeki gizli DevSweep.Quarantine klasörüne taşır. Süresi dolan öğeler uygulama açılışında kalıcı silinir.
      </Text>
    </PageFrame>
  );
}
