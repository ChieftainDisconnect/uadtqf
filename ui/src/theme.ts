import '@fontsource/ibm-plex-sans/400.css';
import '@fontsource/ibm-plex-sans/500.css';
import '@fontsource/ibm-plex-sans/600.css';
import {themePalette} from '@astryxdesign/core/palette';
import {defineTheme} from '@astryxdesign/core/theme';
import {neutralTheme} from '@astryxdesign/theme-neutral/built';

const FONT = {family: 'IBM Plex Sans', fallbacks: '-apple-system, "Segoe UI", Roboto, sans-serif'};

/**
 * DevSweep theme in a dark, violet look: violet accent, near-black dark surfaces,
 * cool grey page in light mode, IBM Plex Sans. Every value is a [light, dark] pair.
 */
export const devsweepTheme = defineTheme({
  name: 'devsweep',
  extends: neutralTheme,
  palette: themePalette({accent: '#7C3AED', neutral: '#6B6B78', recipe: 'astryx-oklch-v2'}),
  typography: {body: FONT, heading: FONT},
  radius: {base: 4, multiplier: 1.25},
  tokens: {
    '--color-accent': ['#7C3AED', '#7C3AED'],
    '--color-on-accent': ['#FFFFFF', '#FFFFFF'],
    '--color-text-accent': ['#6D28D9', '#C4B5FD'],
    '--color-icon-accent': ['#6D28D9', '#C4B5FD'],
    '--color-background-body': ['#F1F4F7', '#0E0E13'],
    '--color-background-surface': ['#FFFFFF', '#121218'],
    '--color-background-card': ['#FFFFFF', '#16161D'],
    '--color-background-muted': ['#F1F4F7', '#1C1C24'],
    '--color-border': ['#E5E5EA', '#26262F'],
    '--color-text-primary': ['#101014', '#F2F2F5'],
    '--color-text-secondary': ['#5B5B66', '#A4A4B0'],
  },
  components: {
    // The side nav panel is painted by the shell (outer, user-chosen mode), so it gets the
    // fixed near-black of a dark app header here; the nav inside uses sidebarTheme in dark mode.
    'app-shell-sidenav': {base: {backgroundColor: '#0B0B10', borderInlineEnd: '1px solid #1F1F27'}},
  },
});

/** Sidebar theme: always dark and a shade deeper than the page, like a dark app header. */
export const sidebarTheme = defineTheme({
  name: 'devsweep-sidebar',
  extends: devsweepTheme,
  tokens: {
    '--color-background-body': ['#0B0B10', '#0B0B10'],
    '--color-background-surface': ['#0B0B10', '#0B0B10'],
    '--color-background-card': ['#16161D', '#16161D'],
    '--color-background-muted': ['#17171E', '#17171E'],
    '--color-border': ['#1F1F27', '#1F1F27'],
  },
});
