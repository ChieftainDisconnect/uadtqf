import {createContext, useContext, useEffect, useMemo, useState} from 'react';
import type {ReactNode} from 'react';
import {on} from './bridge';
import type {DriveSummary, MetricsEvent, SystemMetrics} from './types';

/**
 * Readings that change every second: CPU, memory and drive free space. They live apart from the
 * store, so only the few parts that show them re-render each second, not every page and table.
 */
interface Live {
  metrics: SystemMetrics | null;
  /** The last minute of readings, oldest first. */
  metricsHistory: SystemMetrics[];
  /** Live drive sizes; empty until the first reading, then use the store's drives as fallback. */
  drives: DriveSummary[];
}

const Ctx = createContext<Live>({metrics: null, metricsHistory: [], drives: []});

export function useLive(): Live {
  return useContext(Ctx);
}

export function LiveProvider({initial, children}: {initial: SystemMetrics | null; children: ReactNode}) {
  const [metricsHistory, setMetricsHistory] = useState<SystemMetrics[]>([]);
  const [drives, setDrives] = useState<DriveSummary[]>([]);

  // The first reading arrives with getState, before the first event.
  useEffect(() => {
    if (initial) setMetricsHistory(prev => (prev.length ? prev : [initial]));
  }, [initial]);

  useEffect(
    () =>
      on<MetricsEvent>('metrics', m => {
        setMetricsHistory(prev => [...prev.slice(-59), m.system]);
        setDrives(m.drives);
      }),
    [],
  );

  const value = useMemo(() => ({metrics: metricsHistory.at(-1) ?? null, metricsHistory, drives}), [metricsHistory, drives]);
  return <Ctx.Provider value={value}>{children}</Ctx.Provider>;
}
