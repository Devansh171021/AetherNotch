export const tauri = window.__TAURI__;
export const invoke = (cmd, args = {}) => tauri.core.invoke(cmd, args);
export const listen = (ev, cb) => tauri.event.listen(ev, cb);
export const getWin = () => tauri.window.getCurrentWindow();

function hexToRgb(hex) {
  const h = (hex || '#e11d48').replace('#', '');
  const n = parseInt(h.length === 3 ? h.split('').map(c => c + c).join('') : h, 16);
  return [(n >> 16) & 255, (n >> 8) & 255, n & 255];
}

export function applyTheme(cfg, wp) {
  if (!cfg) return;

  // Theme Mode: auto | dark | light
  let isLight = cfg.themeMode === 'light';
  if (cfg.themeMode === 'auto' && wp && wp.path) isLight = !!wp.isLight;
  document.body.classList.toggle('is-light', isLight);

  // Accent: wallpaper | windows | custom
  let accent = cfg.customAccentHex || '#e11d48';
  if (cfg.accentSource === 'wallpaper' && wp && wp.accentHex) accent = wp.accentHex;
  else if (cfg.accentSource === 'windows') accent = '#3b82f6';

  const [ar, ag, ab] = hexToRgb(accent);
  document.documentElement.style.setProperty('--accent', accent);
  document.documentElement.style.setProperty('--accent-soft', `rgba(${ar},${ag},${ab},0.15)`);
  document.documentElement.style.setProperty('--edge', accent);

  // Material + Tint + Opacity
  const op = cfg.materialMode === 'solid' ? 0.98 : Math.max(0.35, (cfg.glassOpacity || 78) / 100);
  if (cfg.tintHex) {
    const [tr, tg, tb] = hexToRgb(cfg.tintHex);
    document.documentElement.style.setProperty('--surface', `rgba(${tr},${tg},${tb},${op.toFixed(2)})`);
  } else {
    document.documentElement.style.setProperty(
      '--surface',
      isLight ? `rgba(246,247,250,${op.toFixed(2)})` : `rgba(18,18,22,${op.toFixed(2)})`
    );
  }
  document.documentElement.style.setProperty('--blur', cfg.materialMode === 'solid' ? '0px' : '22px');
  document.documentElement.style.setProperty('--grain-op', String((cfg.filmGrain || 0) / 100));
  document.documentElement.style.setProperty('--outline-w', `${((cfg.borderOpacity || 0) > 0 ? 1 : 0)}px`);
  document.documentElement.style.setProperty(
    '--border',
    isLight
      ? `rgba(15,23,42,${((cfg.borderOpacity || 40) / 250).toFixed(2)})`
      : `rgba(255,255,255,${((cfg.borderOpacity || 40) / 220).toFixed(2)})`
  );
}
