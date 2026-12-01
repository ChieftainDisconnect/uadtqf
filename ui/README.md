# Clearo UI

The React 19 + TypeScript + Vite interface of [Clearo](../README.md), built with the
[Astryx](https://www.npmjs.com/package/@astryxdesign/core) design system. Both desktop shells
(WPF + WebView2 on Windows, Photino on macOS) show the same build.

```powershell
npm install
npm run dev     # browser preview with sample data (add ?platform=macos for the macOS view)
npm run build   # writes the production build to ../src/DevSweep.App/wwwroot
npm run lint    # oxlint
```

| File | Purpose |
|---|---|
| `src/bridge.ts` | Talks to the native host with `postMessage`; falls back to `mock.ts` in a browser |
| `src/mock.ts` | Sample data and fake host methods for the browser preview |
| `src/store.tsx` | App state, host actions and toasts |
| `src/live.tsx` | Live metrics, kept apart so they do not re-render the whole app |
| `src/pages/` | One component per page |
| `src/theme.ts` | Clearo theme: violet accent, IBM Plex Sans, always-dark sidebar |

Every new host method needs a matching fake in `mock.ts`, so the preview keeps working.
