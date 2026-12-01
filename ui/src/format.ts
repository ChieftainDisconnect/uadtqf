const nf1 = new Intl.NumberFormat('tr-TR', {maximumFractionDigits: 1, minimumFractionDigits: 1});
const nf0 = new Intl.NumberFormat('tr-TR', {maximumFractionDigits: 0});

export function formatBytes(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  const units = ['KB', 'MB', 'GB', 'TB'];
  let v = bytes / 1024;
  let i = 0;
  while (v >= 1024 && i < units.length - 1) {
    v /= 1024;
    i++;
  }
  return `${v >= 100 ? nf0.format(v) : nf1.format(v)} ${units[i]}`;
}

export function formatCount(n: number): string {
  return nf0.format(n);
}

export function formatAge(days: number | null): string {
  if (days === null) return 'bilinmiyor';
  if (days === 0) return 'bugün';
  if (days === 1) return 'dün';
  return `${nf0.format(days)} gün önce`;
}

const dtf = new Intl.DateTimeFormat('tr-TR', {day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit'});

export function formatDateTime(iso: string): string {
  return dtf.format(new Date(iso));
}

export function daysUntil(iso: string | null): number | null {
  if (!iso) return null;
  return Math.ceil((new Date(iso).getTime() - Date.now()) / 86_400_000);
}

export function daysSince(iso: string | null): number | null {
  if (!iso) return null;
  return Math.max(0, Math.floor((Date.now() - new Date(iso).getTime()) / 86_400_000));
}

/** "C: · Sistem", "D: · Veri" (the volume label when it has one). */
export function driveTitle(d: {name: string; label: string; isSystem: boolean}): string {
  // C:\ on Windows; on macOS / is the start-up disk and /Volumes/X an external one.
  const letter = d.name === '/' ? 'Macintosh HD' : d.name.replace(/[\\/]$/, '');
  const label = d.label || (d.isSystem ? 'Sistem' : 'Yerel disk');
  return `${letter} · ${label}`;
}

export const KIND_LABEL: Record<string, string> = {
  dotnet: '.NET',
  node: 'Node/Angular',
  flutter: 'Flutter',
  swift: 'Swift paketi',
};
