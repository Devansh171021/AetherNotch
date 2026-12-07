export const tauri = window.__TAURI__;
export const invoke = (cmd, args = {}) => tauri.core.invoke(cmd, args);
export const listen = (ev, cb) => tauri.event.listen(ev, cb);
export const getWin = () => tauri.window.getCurrentWindow();

export function applyTheme(cfg, wp) {
  if (!cfg) return;
  let theme = cfg.themePreset || 'ember';
  if (cfg.autoWallpaperMode && wp && wp.path) {
    theme = wp.isLight ? 'silver' : 'ember';
  }
  document.body.dataset.theme = theme;

  const isLight = theme === 'silver' || theme === 'sakura';
  document.body.classList.toggle('is-light', isLight);

  if (cfg.autoWallpaperAccent && wp && wp.accentHex) {
    document.documentElement.style.setProperty('--accent', wp.accentHex);
    document.documentElement.style.setProperty('--edge', wp.accentHex);
  } else {
    document.documentElement.style.removeProperty('--accent');
    document.documentElement.style.setProperty('--edge', cfg.edgeLightColor || '#f27a2e');
  }

  document.documentElement.style.setProperty('--edge-op', String((cfg.edgeLightIntensity || 80) / 100));
  document.documentElement.style.setProperty(
    '--edge-dur',
    cfg.edgeLightSpeed === 'fast' ? '1.8s' : cfg.edgeLightSpeed === 'slow' ? '5.4s' : '3.3s'
  );
  document.documentElement.style.setProperty('--outline-w', cfg.outlineEnabled ? `${cfg.outlineWidth || 1}px` : '0px');
}
