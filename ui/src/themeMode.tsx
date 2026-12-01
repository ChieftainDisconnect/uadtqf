import {createContext, useContext, useMemo, useState} from 'react';
import type {ReactNode} from 'react';
import {Theme} from '@astryxdesign/core/theme';
import {devsweepTheme} from './theme';
import type {ThemeMode} from './types';

interface ThemeModeValue {
  mode: ThemeMode;
  setMode: (mode: ThemeMode) => void;
}

const Ctx = createContext<ThemeModeValue | null>(null);

export function useThemeMode(): ThemeModeValue {
  const v = useContext(Ctx);
  if (!v) throw new Error('ThemeModeProvider eksik');
  return v;
}

/** Root theme whose light/dark mode the user picks (Açık, Koyu, Sistem). */
export function ThemeModeProvider({children}: {children: ReactNode}) {
  const [mode, setMode] = useState<ThemeMode>('system');
  const value = useMemo(() => ({mode, setMode}), [mode]);
  return (
    <Ctx.Provider value={value}>
      <Theme theme={devsweepTheme} mode={mode}>
        {children}
      </Theme>
    </Ctx.Provider>
  );
}
