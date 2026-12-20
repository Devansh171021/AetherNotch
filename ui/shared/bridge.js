export const tauri = window.__TAURI__;
export const invoke = (cmd, args = {}) => tauri.core.invoke(cmd, args);
export const listen = (ev, cb) => tauri.event.listen(ev, cb);
export const getWin = () => tauri.window.getCurrentWindow();

function hexToRgb(hex) {
  const h = (hex || '#38bdf8').replace('#', '');
  const n = parseInt(h.length === 3 ? h.split('').map(c => c + c).join('') : h, 16);
  return [(n >> 16) & 255, (n >> 8) & 255, n & 255];
}

export function applyTheme(cfg, wp) {
  if (!cfg) return;

  // Theme Mode: midnight | auto | dark | light
  const mode = cfg.themeMode || 'midnight';
  let isLight = mode === 'light';
  let isMidnight = mode === 'midnight';
  if (mode === 'auto' && wp && wp.path) isLight = !!wp.isLight;
  document.body.classList.toggle('is-light', isLight);
  document.body.classList.toggle('is-midnight', isMidnight);
  document.body.classList.toggle('is-obsidian', mode === 'dark');

  // Accent: wallpaper | windows (real DWM AccentColor) | custom
  let accent = cfg.customAccentHex || '#38bdf8';
  if (cfg.accentSource === 'wallpaper' && wp && wp.accentHex) accent = wp.accentHex;
  else if (cfg.accentSource === 'windows') accent = (wp && wp.winAccentHex) ? wp.winAccentHex : '#38bdf8';

  const [ar, ag, ab] = hexToRgb(accent);
  document.documentElement.style.setProperty('--accent', accent);
  document.documentElement.style.setProperty('--accent-soft', `rgba(${ar},${ag},${ab},0.18)`);

  // Edge Light Color, Intensity & Speed
  const edgeCol = cfg.edgeLightColor || accent;
  const edgeOp = Math.max(0.15, Math.min(1, (cfg.edgeLightIntensity ?? 80) / 100));
  const edgeDur = cfg.edgeLightSpeed === 'slow' ? '7s' : (cfg.edgeLightSpeed === 'fast' ? '1.8s' : '3.8s');
  document.documentElement.style.setProperty('--edge', edgeCol);
  document.documentElement.style.setProperty('--edge-op', edgeOp.toFixed(2));
  document.documentElement.style.setProperty('--edge-dur', edgeDur);

  // Material + Tint + Opacity
  const op = cfg.materialMode === 'solid' ? 0.98 : Math.max(0.35, (cfg.glassOpacity || 72) / 100);
  if (cfg.tintHex) {
    const [tr, tg, tb] = hexToRgb(cfg.tintHex);
    document.documentElement.style.setProperty('--surface', `rgba(${tr},${tg},${tb},${op.toFixed(2)})`);
  } else if (isLight) {
    document.documentElement.style.setProperty('--surface', `rgba(246,247,250,${op.toFixed(2)})`);
  } else if (isMidnight) {
    document.documentElement.style.setProperty('--surface', `rgba(12,17,38,${op.toFixed(2)})`);
  } else {
    document.documentElement.style.setProperty('--surface', `rgba(18,18,22,${op.toFixed(2)})`);
  }

  document.documentElement.style.setProperty('--blur', cfg.materialMode === 'solid' ? '0px' : '28px');
  document.documentElement.style.setProperty('--grain-op', String((cfg.filmGrain || 0) / 100));
  document.documentElement.style.setProperty('--outline-w', `${((cfg.borderOpacity || 0) > 0 ? 1 : 0)}px`);
  document.documentElement.style.setProperty(
    '--border',
    isLight
      ? `rgba(15,23,42,${((cfg.borderOpacity || 40) / 250).toFixed(2)})`
      : isMidnight
        ? `rgba(148,163,224,${((cfg.borderOpacity || 45) / 240).toFixed(2)})`
        : `rgba(255,255,255,${((cfg.borderOpacity || 40) / 220).toFixed(2)})`
  );
}
