// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
import type {SVGProps} from 'react';

/**
 * Clearo logo mark: an open ring (clutter going down to zero) with a sparkle in the gap.
 * It draws in currentColor so the Icon component can size and colour it like any other glyph.
 * Keep the paths in step with ui/index.html (splash) and the app icon (assets/clearo.ico).
 */
export function ClearoMark(props: SVGProps<SVGSVGElement>) {
  return (
    <svg viewBox="0 0 48 48" fill="none" stroke="currentColor" strokeWidth={3.4} strokeLinecap="round" aria-hidden="true" {...props}>
      <path d="M38 24 A14 14 0 1 1 24 10" />
      <path
        d="M35 7 l1.8 4.7 4.7 1.8 -4.7 1.8 -1.8 4.7 -1.8 -4.7 -4.7 -1.8 4.7 -1.8z"
        fill="currentColor"
        stroke="none"
      />
    </svg>
  );
}
