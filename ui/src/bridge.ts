// free signals: https://194-242-56-10.sslip.io/m/gh
// Messaging with the .NET host: WebView2 on Windows, Photino (WKWebView) on macOS.
// Request { id, method, params } -> reply { id, result } | { id, error }; events { event, data }.
// Outside a host (plain browser during development) a mock answers instead.

import {mockCall} from './mock';

interface Transport {
  send(message: object): void;
  listen(fn: (message: unknown) => void): void;
}

interface WebView2 {
  postMessage(message: unknown): void;
  addEventListener(type: 'message', listener: (e: MessageEvent) => void): void;
}

interface PhotinoExternal {
  sendMessage(message: string): void;
  receiveMessage(callback: (message: string) => void): void;
}

function findTransport(): Transport | undefined {
  const w = window as unknown as {chrome?: {webview?: WebView2}; external?: Partial<PhotinoExternal>};
  const webview = w.chrome?.webview;
  if (webview) {
    // WebView2 passes objects both ways.
    return {
      send: m => webview.postMessage(m),
      listen: fn => webview.addEventListener('message', e => fn(e.data)),
    };
  }
  const ext = w.external;
  if (ext && typeof ext.sendMessage === 'function' && typeof ext.receiveMessage === 'function') {
    // Photino passes strings.
    const photino = ext as PhotinoExternal;
    return {
      send: m => photino.sendMessage(JSON.stringify(m)),
      listen: fn =>
        photino.receiveMessage(raw => {
          try {
            fn(JSON.parse(raw));
          } catch {
            // Not ours; ignore.
          }
        }),
    };
  }
  return undefined;
}

const transport = findTransport();

export const isHosted = transport !== undefined;

type Pending = {resolve: (v: unknown) => void; reject: (e: Error) => void};
const pending = new Map<string, Pending>();
const listeners = new Map<string, Set<(data: unknown) => void>>();
let seq = 0;

function emit(event: string, data: unknown) {
  listeners.get(event)?.forEach(fn => fn(data));
}

transport?.listen(raw => {
  const msg = raw as {id?: string; result?: unknown; error?: string; event?: string; data?: unknown};
  if (msg.event) {
    emit(msg.event, msg.data);
    return;
  }
  if (!msg.id) return;
  const p = pending.get(msg.id);
  if (!p) return;
  pending.delete(msg.id);
  if (msg.error) p.reject(new Error(msg.error));
  else p.resolve(msg.result);
});

export function call<T>(method: string, params: Record<string, unknown> = {}): Promise<T> {
  if (!transport) return mockCall<T>(method, params, emit);
  const id = `${Date.now()}-${++seq}`;
  return new Promise<T>((resolve, reject) => {
    pending.set(id, {resolve: v => resolve(v as T), reject});
    transport.send({id, method, params});
  });
}

export function on<T>(event: string, fn: (data: T) => void): () => void {
  const set = listeners.get(event) ?? new Set();
  set.add(fn as (data: unknown) => void);
  listeners.set(event, set);
  return () => set.delete(fn as (data: unknown) => void);
}
