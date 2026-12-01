import {Card} from '@astryxdesign/core/Card';
import {Grid} from '@astryxdesign/core/Grid';
import {HStack, StackItem, VStack} from '@astryxdesign/core/Stack';
import {StatusDot} from '@astryxdesign/core/StatusDot';
import {Text} from '@astryxdesign/core/Text';
import {Area, AreaChart, ResponsiveContainer, YAxis} from 'recharts';
import {formatBytes} from '../format';
import {useLive} from '../live';
import {useStore} from '../store';
import type {DriveSummary, SystemMetrics} from '../types';

// Chart colours come from the theme's tokens, so they follow light and dark mode.
const ACCENT = 'var(--color-accent)';
const WARNING = 'var(--color-warning)';

function Sparkline({data, value}: {data: number[]; value: number}) {
  const color = value >= 85 ? WARNING : ACCENT;
  return (
    <ResponsiveContainer width="100%" height={48}>
      <AreaChart data={data.map((v, i) => ({i, v}))} margin={{top: 2, right: 0, left: 0, bottom: 0}}>
        <YAxis hide domain={[0, 100]} />
        <Area type="monotone" dataKey="v" stroke={color} strokeWidth={2} fill={color} fillOpacity={0.14} isAnimationActive={false} dot={false} />
      </AreaChart>
    </ResponsiveContainer>
  );
}

function Tile({label, percent, detail, series}: {label: string; percent: number; detail: string; series: number[]}) {
  return (
    <Card padding={4}>
      <VStack gap={2}>
        <Text type="label" color="secondary">
          {label}
        </Text>
        <Text type="display-3" hasTabularNumbers>
          %{Math.round(percent)}
        </Text>
        <Sparkline data={series} value={percent} />
        <Text type="supporting" color="secondary" maxLines={1}>
          {detail}
        </Text>
      </VStack>
    </Card>
  );
}

function formatUptime(seconds: number): string {
  const d = Math.floor(seconds / 86_400);
  const h = Math.floor((seconds % 86_400) / 3600);
  const m = Math.floor((seconds % 3600) / 60);
  return d > 0 ? `${d} gün ${h} sa` : `${h} sa ${m} dk`;
}

const fullPercent = (d: DriveSummary) => (d.totalBytes ? ((d.totalBytes - d.freeBytes) / d.totalBytes) * 100 : 0);

const ramPercent = (m: SystemMetrics) => (m.ramTotalBytes ? (m.ramUsedBytes / m.ramTotalBytes) * 100 : 0);

/** Live CPU, memory and disk load (disk fullness on macOS), updated every second by the host. */
export function SystemPanel() {
  const {metrics, metricsHistory, drives: liveDrives} = useLive();
  const {drives: knownDrives} = useStore();
  const drives = liveDrives.length ? liveDrives : knownDrives;
  const systemDrive = drives.find(d => d.isSystem) ?? drives[0];
  if (!metrics) return null;
  return (
    <VStack gap={3}>
      <HStack gap={2} vAlign="center">
        <StackItem size="fill">
          <HStack gap={2} vAlign="center">
            <StatusDot variant="success" label="Canlı" />
            <Text type="label" color="accent">
              Sistem durumu · canlı
            </Text>
          </HStack>
        </StackItem>
        <Text type="supporting" color="secondary">
          Açık kalma süresi {formatUptime(metrics.uptimeSeconds)}
        </Text>
      </HStack>
      <Grid columns={{minWidth: 240, repeat: 'fit'}} gap={3}>
        <Tile label="İşlemci" percent={metrics.cpuPercent} detail="Son 1 dakika" series={metricsHistory.map(m => m.cpuPercent)} />
        <Tile
          label="Bellek"
          percent={ramPercent(metrics)}
          detail={`${formatBytes(metrics.ramUsedBytes)} / ${formatBytes(metrics.ramTotalBytes)}`}
          series={metricsHistory.map(ramPercent)}
        />
        {metrics.diskActivePercent !== null ? (
          <Tile
            label="Disk etkinliği"
            percent={metrics.diskActivePercent}
            detail={`Okuma ${formatBytes(metrics.diskReadBytesPerSec ?? 0)}/sn · yazma ${formatBytes(metrics.diskWriteBytesPerSec ?? 0)}/sn`}
            series={metricsHistory.map(m => m.diskActivePercent ?? 0)}
          />
        ) : (
          // macOS does not report disk activity to apps; the start-up disk's fullness is shown instead.
          systemDrive && (
            <Tile
              label="Disk doluluğu"
              percent={fullPercent(systemDrive)}
              detail={`Boş ${formatBytes(systemDrive.freeBytes)} / ${formatBytes(systemDrive.totalBytes)}`}
              series={metricsHistory.map(() => fullPercent(systemDrive))}
            />
          )
        )}
      </Grid>
    </VStack>
  );
}
