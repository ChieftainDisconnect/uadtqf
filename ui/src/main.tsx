// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
import '@astryxdesign/core/reset.css';
import '@astryxdesign/core/astryx.css';
import '@astryxdesign/theme-neutral/theme.css';
import {StrictMode} from 'react';
import {createRoot} from 'react-dom/client';
import App from './App';
import {StoreProvider} from './store';
import {ThemeModeProvider} from './themeMode';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <ThemeModeProvider>
      <StoreProvider>
        <App />
      </StoreProvider>
    </ThemeModeProvider>
  </StrictMode>,
);
