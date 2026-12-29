export const tauri = window.__TAURI__;
export const invoke = (cmd, args = {}) => tauri.core.invoke(cmd, args);
export const listen = (ev, cb) => tauri.event.listen(ev, cb);
export const getWin = () => tauri.window.getCurrentWindow();

export const SKINS = [
  {
    id: 'dark', label: 'Warm Graphite', desc: 'Charcoal, cream ink, ember',
    isLight: false, accent: '#e87a35', surfRgb: [20, 19, 18], sceneId: 0,
    swatchCss: 'radial-gradient(circle at 30% 25%, #e87a35 0%, #3a261c 42%, #141312 100%)',
  },
  {
    id: 'obsidian', label: 'Obsidian', desc: 'Neutral pure dark hairline',
    isLight: false, accent: '#f2f2f2', surfRgb: [14, 14, 15], sceneId: 0,
    swatchCss: 'radial-gradient(circle at 32% 28%, #5a5a5e 0%, #1c1c1e 48%, #09090a 100%)',
  },
  {
    id: 'midnight', label: 'Ink Midnight', desc: 'Deep slate-indigo calm',
    isLight: false, accent: '#6c8cff', surfRgb: [11, 13, 20], sceneId: 0,
    swatchCss: 'radial-gradient(circle at 32% 28%, #6c8cff 0%, #1a2138 48%, #07080d 100%)',
  },
  {
    id: 'light', label: 'Paper Light', desc: 'Warm ivory and soft ink',
    isLight: true, accent: '#d96b27', surfRgb: [246, 243, 238], sceneId: 0,
    swatchCss: 'radial-gradient(circle at 30% 25%, #ffffff 0%, #f1e9dc 55%, #d96b27 100%)',
  },
  {
    id: 'daylight', label: 'Daylight', desc: 'Fresh sky, emerald & gold',
    isLight: true, accent: '#23803a', surfRgb: [244, 249, 241], sceneId: 1,
    swatchCss: 'linear-gradient(180deg, #4da3ff 0%, #9cd4ff 48%, #52b034 52%, #23803a 100%)',
  },
  {
    id: 'liquid', label: 'Liquid Pearl', desc: 'Iridescent frosted glass',
    isLight: true, accent: '#5b6cf9', surfRgb: [243, 245, 252], sceneId: 2,
    swatchCss: 'linear-gradient(135deg, #c7f0ff 0%, #e4d8ff 46%, #ffd6eb 78%, #5b6cf9 100%)',
  },
  {
    id: 'synthwave', label: 'Synthwave', desc: 'Sunset plum, magenta & cyan',
    isLight: false, accent: '#ff4fd8', surfRgb: [18, 10, 36], sceneId: 3,
    swatchCss: 'linear-gradient(180deg, #1b0b3b 0%, #7a1f7a 42%, #ff9b42 60%, #120a24 62%, #38e8ff 100%)',
  },
  {
    id: 'sakura', label: 'Sakura', desc: 'Soft blush and rose ink',
    isLight: true, accent: '#d9487a', surfRgb: [255, 245, 247], sceneId: 4,
    swatchCss: 'linear-gradient(180deg, #fff5f7 0%, #ffc7d8 56%, #d9487a 100%)',
  },
  {
    id: 'brutalist', label: 'Brutalist', desc: 'Crisp paper & hard ink edge',
    isLight: true, accent: '#ffd83a', surfRgb: [255, 253, 245], sceneId: 0,
    swatchCss: 'conic-gradient(from 45deg, #ffd83a 0 40%, #fffdf5 40% 72%, #e5484d 72% 88%, #141312 88% 100%)',
  },
  {
    id: 'terminal', label: 'Terminal', desc: 'Phosphor green CRT mono',
    isLight: false, accent: '#39ff88', surfRgb: [8, 15, 10], sceneId: 5,
    swatchCss: 'radial-gradient(circle at 38% 36%, #39ff88 0%, #0d331d 38%, #050a06 100%)',
  },
  {
    id: 'deepspace', label: 'Deep Space', desc: 'Cosmic violet & aurora cyan',
    isLight: false, accent: '#5ce1e6', surfRgb: [10, 9, 24], sceneId: 6,
    swatchCss: 'radial-gradient(circle at 70% 30%, #5ce1e6 0%, #3d2c8d 42%, #06050f 100%)',
  },
];

export const SKIN_MAP = Object.fromEntries(SKINS.map(s => [s.id, s]));

export function getSkin(mode, wp) {
  let id = mode || 'dark';
  if (id === 'auto') id = (wp && wp.path && wp.isLight) ? 'light' : 'dark';
  return SKIN_MAP[id] || SKIN_MAP.dark;
}

export function esc(s) {
  return String(s ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

export function safeImg(url) {
  const s = String(url ?? '').trim();
  if (!s) return '';
  if (s.startsWith('data:image/') || s.startsWith('blob:') || s.startsWith('https://') || s.startsWith('http://')) {
    return esc(s);
  }
  return '';
}

const ICONS = {
  home: '<path d="M3 10.5 12 3l9 7.5V20a1 1 0 0 1-1 1h-5v-6H9v6H4a1 1 0 0 1-1-1z"/>',
  cpu: '<rect x="5" y="5" width="14" height="14" rx="2"/><rect x="9" y="9" width="6" height="6"/><path d="M9 2v3M15 2v3M9 19v3M15 19v3M2 9h3M2 15h3M19 9h3M19 15h3"/>',
  music: '<path d="M9 18V5l12-2v13"/><circle cx="6" cy="18" r="3"/><circle cx="18" cy="16" r="3"/>',
  timer: '<circle cx="12" cy="13" r="8"/><path d="M12 9v4l2.5 2"/><path d="M9 2h6"/>',
  clipboard: '<rect x="8" y="2" width="8" height="4" rx="1"/><path d="M16 4h2a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2h2"/>',
  folder: '<path d="M22 19a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h5l2 3h9a2 2 0 0 1 2 2z"/>',
  file: '<path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><polyline points="14 2 14 8 20 8"/>',
  cloud: '<path d="M17.5 19H9a7 7 0 1 1 6.71-9h1.79a4.5 4.5 0 1 1 0 9Z"/>',
  swap: '<path d="M3 12h18M8 7l-5 5 5 5M16 7l5 5-5 5"/>',
  edit: '<path d="M12 20h9"/><path d="M16.5 3.5a2.12 2.12 0 0 1 3 3L7 19l-4 1 1-4Z"/>',
  grid: '<rect x="3" y="3" width="7" height="7" rx="1.5"/><rect x="14" y="3" width="7" height="7" rx="1.5"/><rect x="3" y="14" width="7" height="7" rx="1.5"/><rect x="14" y="14" width="7" height="7" rx="1.5"/>',
  settings: '<circle cx="12" cy="12" r="3"/><path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 0 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 0 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 0 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 0 1 0-4h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 0 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 0 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 0 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9c.26.6.85 1 1.51 1H21a2 2 0 0 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1z"/>',
  pin: '<path d="M12 17v5"/><path d="M9 10.76a2 2 0 0 1-1.11 1.79l-1.78.9A2 2 0 0 0 5 15.24V16h14v-.76a2 2 0 0 0-1.11-1.79l-1.78-.9A2 2 0 0 1 15 10.76V7a1 1 0 0 1 1-1 2 2 0 0 0 0-4H8a2 2 0 0 0 0 4 1 1 0 0 1 1 1z"/>',
  x: '<path d="M18 6 6 18M6 6l12 12"/>',
  check: '<polyline points="20 6 9 17 4 12"/>',
  play: '<polygon points="6 4 20 12 6 20 6 4"/>',
  pause: '<rect x="6" y="4" width="4" height="16"/><rect x="14" y="4" width="4" height="16"/>',
  prev: '<polygon points="19 20 9 12 19 4 19 20"/><line x1="5" y1="19" x2="5" y2="5"/>',
  next: '<polygon points="5 4 15 12 5 20 5 4"/><line x1="19" y1="5" x2="19" y2="19"/>',
  stop: '<rect x="6" y="6" width="12" height="12" rx="1"/>',
  volume: '<polygon points="11 5 6 9 2 9 2 15 6 15 11 19 11 5"/><path d="M15.54 8.46a5 5 0 0 1 0 7.07"/>',
  mute: '<polygon points="11 5 6 9 2 9 2 15 6 15 11 19 11 5"/><line x1="23" y1="9" x2="17" y2="15"/><line x1="17" y1="9" x2="23" y2="15"/>',
  wifi: '<path d="M5 12.55a11 11 0 0 1 14.08 0"/><path d="M8.53 16.11a6 6 0 0 1 6.95 0"/><circle cx="12" cy="20" r="1"/>',
  ethernet: '<rect x="3" y="4" width="18" height="12" rx="2"/><path d="M8 20h8M12 16v4"/>',
  wifiOff: '<line x1="2" y1="2" x2="22" y2="22"/><path d="M8.5 16.5a5 5 0 0 1 7 0"/><circle cx="12" cy="20" r="1"/>',
  bluetooth: '<polyline points="6.5 6.5 17.5 17.5 12 23 12 1 17.5 6.5 6.5 17.5"/>',
  moon: '<path d="M21 12.79A9 9 0 1 1 11.21 3 7 7 0 0 0 21 12.79z"/>',
  sun: '<circle cx="12" cy="12" r="4"/><path d="M12 2v2M12 20v2M4.93 4.93l1.41 1.41M17.66 17.66l1.41 1.41M2 12h2M20 12h2"/>',
  coffee: '<path d="M17 8h1a4 4 0 1 1 0 8h-1"/><path d="M3 8h14v9a4 4 0 0 1-4 4H7a4 4 0 0 1-4-4Z"/><path d="M6 2v3M10 2v3M14 2v3"/>',
  shield: '<path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z"/>',
  sliders: '<line x1="4" y1="21" x2="4" y2="14"/><line x1="4" y1="10" x2="4" y2="3"/><line x1="12" y1="21" x2="12" y2="12"/><line x1="12" y1="8" x2="12" y2="3"/><line x1="20" y1="21" x2="20" y2="16"/><line x1="20" y1="12" x2="20" y2="3"/><line x1="1" y1="14" x2="7" y2="14"/><line x1="9" y1="8" x2="15" y2="8"/><line x1="17" y1="16" x2="23" y2="16"/>',
  headphones: '<path d="M3 18v-6a9 9 0 0 1 18 0v6"/><path d="M21 19a2 2 0 0 1-2 2h-1a2 2 0 0 1-2-2v-3a2 2 0 0 1 2-2h3zM3 19a2 2 0 0 0 2 2h1a2 2 0 0 0 2-2v-3a2 2 0 0 0-2-2H3z"/>',
  lock: '<rect x="3" y="11" width="18" height="11" rx="2"/><path d="M7 11V7a5 5 0 0 1 10 0v4"/>',
  logout: '<path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4"/><polyline points="16 17 21 12 16 7"/><line x1="21" y1="12" x2="9" y2="12"/>',
  power: '<path d="M18.36 6.64a9 9 0 1 1-12.73 0"/><line x1="12" y1="2" x2="12" y2="12"/>',
  refresh: '<path d="M21 12a9 9 0 1 1-2.64-6.36L21 8"/><polyline points="21 3 21 8 16 8"/>',
  search: '<circle cx="11" cy="11" r="7"/><path d="m21 21-4.3-4.3"/>',
  globe: '<circle cx="12" cy="12" r="10"/><line x1="2" y1="12" x2="22" y2="12"/><path d="M12 2a15.3 15.3 0 0 1 4 10 15.3 15.3 0 0 1-4 10 15.3 15.3 0 0 1-4-10 15.3 15.3 0 0 1 4-10z"/>',
  mic: '<path d="M12 1a3 3 0 0 0-3 3v8a3 3 0 0 0 6 0V4a3 3 0 0 0-3-3z"/><path d="M19 10v2a7 7 0 0 1-14 0v-2"/>',
  camera: '<path d="M23 19a2 2 0 0 1-2 2H3a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h4l2-3h6l2 3h4a2 2 0 0 1 2 2z"/><circle cx="12" cy="13" r="4"/>',
  flame: '<path d="M8.5 14.5A2.5 2.5 0 0 0 11 12c0-1.38-.5-2-1-3-1.072-2.143-.224-4.054 2-6 .5 2.5 2 4.9 4 6.5 2 1.6 3 3.5 3 5.5a7 7 0 1 1-14 0c0-1.153.433-2.294 1-3a2.5 2.5 0 0 0 2.5 2.5z"/>',
  plug: '<path d="M12 22v-5"/><path d="M9 8V2"/><path d="M15 8V2"/><path d="M18 8v5a6 6 0 0 1-12 0V8Z"/>',
  bolt: '<polygon points="13 2 3 14 12 14 11 22 21 10 12 10 13 2"/>',
  keyboard: '<rect x="2" y="6" width="20" height="12" rx="2"/><path d="M6 10h2M10 10h2M14 10h4M8 14h8"/>',
  smile: '<circle cx="12" cy="12" r="10"/><path d="M8 14s1.5 2 4 2 4-2 4-2"/><line x1="9" y1="9" x2="9.01" y2="9"/><line x1="15" y1="9" x2="15.01" y2="9"/>',
  battery: '<rect x="2" y="7" width="18" height="10" rx="2"/><line x1="22" y1="11" x2="22" y2="13"/>',
  gamepad: '<line x1="6" y1="12" x2="10" y2="12"/><line x1="8" y1="10" x2="8" y2="14"/><circle cx="15" cy="13" r="1"/><circle cx="17" cy="11" r="1"/><rect x="2" y="6" width="20" height="12" rx="4"/>',
  code: '<polyline points="16 18 22 12 16 6"/><polyline points="8 6 2 12 8 18"/>',
  video: '<rect x="2" y="6" width="14" height="12" rx="2"/><path d="m22 8-6 4 6 4V8z"/>',
  circle: '<circle cx="12" cy="12" r="9"/>',
  terminal: '<polyline points="4 17 10 11 4 5"/><line x1="12" y1="19" x2="20" y2="19"/>',
  palette: '<circle cx="13.5" cy="6.5" r=".5"/><circle cx="17.5" cy="10.5" r=".5"/><circle cx="8.5" cy="7.5" r=".5"/><circle cx="6.5" cy="12.5" r=".5"/><path d="M12 2C6.5 2 2 6.5 2 12s4.5 10 10 10c.9 0 1.6-.7 1.6-1.6 0-.4-.2-.8-.4-1.1-.3-.3-.4-.7-.4-1.1 0-.9.7-1.6 1.6-1.6H16c3.3 0 6-2.7 6-6 0-4.9-4.5-8.6-10-8.6z"/>',
  chevLeft: '<polyline points="15 18 9 12 15 6"/>',
  chevRight: '<polyline points="9 18 15 12 9 6"/>',
};

export function icon(name, size = 16) {
  const body = ICONS[name] || ICONS.circle;
  return `<svg width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${body}</svg>`;
}

function hexToRgb(hex) {
  const h = String(hex || '#e87a35').replace('#', '');
  const full = h.length === 3 ? h.split('').map(c => c + c).join('') : h;
  if (!/^[0-9a-fA-F]{6}$/.test(full)) return [232, 122, 53];
  const n = parseInt(full, 16);
  return [(n >> 16) & 255, (n >> 8) & 255, n & 255];
}

function relativeLuminance(r, g, b) {
  const ch = v => {
    const x = v / 255;
    return x <= 0.03928 ? x / 12.92 : Math.pow((x + 0.055) / 1.055, 2.4);
  };
  return 0.2126 * ch(r) + 0.7152 * ch(g) + 0.0722 * ch(b);
}

export function transitionTheme(evt, applyFn) {
  const root = document.documentElement;
  let rx = '50%', ry = '50%';
  if (evt && typeof evt.clientX === 'number' && typeof evt.clientY === 'number') {
    rx = `${Math.round(evt.clientX)}px`;
    ry = `${Math.round(evt.clientY)}px`;
  } else if (evt && evt.currentTarget && evt.currentTarget.getBoundingClientRect) {
    const b = evt.currentTarget.getBoundingClientRect();
    rx = `${Math.round(b.left + b.width / 2)}px`;
    ry = `${Math.round(b.top + b.height / 2)}px`;
  }
  root.style.setProperty('--rx', rx);
  root.style.setProperty('--ry', ry);
  const reduced = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  if (!reduced && typeof document.startViewTransition === 'function') {
    document.startViewTransition(() => { applyFn(); });
  } else {
    applyFn();
  }
}

export function applySkinSelection(cfg, skinId) {
  if (!cfg) return cfg;
  const skin = SKIN_MAP[skinId];
  cfg.themeMode = skinId;
  if (skin) {
    cfg.accentSource = 'custom';
    cfg.customAccentHex = skin.accent;
    cfg.edgeLightColor = skin.accent;
    cfg.tintHex = '';
  }
  return cfg;
}

export function applyTheme(cfg, wp) {
  if (!cfg) return;

  const skin = getSkin(cfg.themeMode, wp);
  const isLight = skin.isLight;
  const isMidnight = skin.id === 'midnight';
  const isObsidian = skin.id === 'obsidian';

  document.body.dataset.skin = skin.id;
  document.body.classList.toggle('is-light', isLight);
  document.body.classList.toggle('is-midnight', isMidnight);
  document.body.classList.toggle('is-obsidian', isObsidian);
  document.body.classList.toggle('is-dark', !isLight && !isMidnight && !isObsidian);

  let accent = cfg.customAccentHex || skin.accent;
  if (cfg.accentSource === 'wallpaper' && wp && wp.accentHex) accent = wp.accentHex;
  else if (cfg.accentSource === 'windows') accent = (wp && wp.winAccentHex) ? wp.winAccentHex : skin.accent;

  const [ar, ag, ab] = hexToRgb(accent);
  const lum = relativeLuminance(ar, ag, ab);
  const accentInk = lum > 0.35 ? '#141312' : '#fdfbf8';
  document.documentElement.style.setProperty('--accent', accent);
  document.documentElement.style.setProperty('--accent-rgb', `${ar}, ${ag}, ${ab}`);
  document.documentElement.style.setProperty('--accent-ink', accentInk);
  document.documentElement.style.setProperty('--accent-soft', `rgba(${ar},${ag},${ab},0.14)`);

  const edgeCol = cfg.edgeLightColor || accent;
  const edgeOp = Math.max(0.15, Math.min(0.95, (cfg.edgeLightIntensity ?? 72) / 100));
  const edgeDur = cfg.edgeLightSpeed === 'slow' ? '7s' : (cfg.edgeLightSpeed === 'fast' ? '2.2s' : '4.5s');
  document.documentElement.style.setProperty('--edge', edgeCol);
  document.documentElement.style.setProperty('--edge-op', edgeOp.toFixed(2));
  document.documentElement.style.setProperty('--edge-dur', edgeDur);

  const mat = cfg.materialMode || 'liquid';
  const minFloor = isLight ? 0.86 : 0.84;
  const baseOp = mat === 'solid'
    ? 0.99
    : mat === 'liquid'
      ? Math.max(minFloor, Math.min(0.96, ((cfg.glassOpacity || 88) + 4) / 100))
      : Math.max(minFloor + 0.02, Math.min(0.97, ((cfg.glassOpacity || 90) + 2) / 100));
  let surfRgb = skin.surfRgb.slice();
  if (cfg.tintHex) surfRgb = hexToRgb(cfg.tintHex);
  const surfVal = `rgba(${surfRgb[0]},${surfRgb[1]},${surfRgb[2]},${baseOp.toFixed(2)})`;
  document.documentElement.style.setProperty('--surface', surfVal);
  document.documentElement.style.setProperty('--glass-bg', surfVal);
  document.documentElement.style.setProperty('--bg-rgb', `${surfRgb[0]}, ${surfRgb[1]}, ${surfRgb[2]}`);

  const blurVal = mat === 'solid' ? '0px' : (mat === 'liquid' ? '28px' : '18px');
  const satVal = mat === 'liquid' ? '155%' : (mat === 'solid' ? '100%' : '115%');
  document.documentElement.style.setProperty('--blur', blurVal);
  document.documentElement.style.setProperty('--glass-blur', blurVal);
  document.documentElement.style.setProperty('--glass-sat', satVal);
  document.documentElement.style.setProperty(
    '--glass-specular',
    skin.id === 'brutalist' || mat === 'solid'
      ? 'none'
      : isLight
        ? 'inset 0 1px 0 rgba(255,255,255,0.92), inset 0 -1px 0 rgba(28,25,22,0.06)'
        : (mat === 'liquid'
            ? 'inset 0 1px 0 rgba(255,255,255,0.18), inset 0 -1px 0 rgba(0,0,0,0.32)'
            : 'inset 0 1px 0 rgba(255,255,255,0.08)')
  );
  document.documentElement.style.setProperty('--grain-op', String((cfg.filmGrain || 0) / 100));
  if (skin.id === 'brutalist') {
    document.documentElement.style.setProperty('--outline-w', '2px');
    document.documentElement.style.setProperty('--border', '#141312');
    document.documentElement.style.setProperty('--glass-rim', '#141312');
  } else {
    document.documentElement.style.setProperty('--outline-w', `${(cfg.borderOpacity ?? 50) > 0 ? 1 : 0}px`);
    const bop = Math.max(0, Math.min(100, cfg.borderOpacity ?? 50));
    const borderCol = skin.id === 'synthwave'
      ? `rgba(56,232,255,${(0.12 + bop / 320).toFixed(3)})`
      : skin.id === 'terminal'
        ? `rgba(57,255,136,${(0.14 + bop / 280).toFixed(3)})`
        : isLight
          ? `rgba(28,25,22,${(0.03 + bop / 700).toFixed(3)})`
          : `rgba(238,235,229,${(0.02 + bop / 750).toFixed(3)})`;
    document.documentElement.style.setProperty('--border', borderCol);
    document.documentElement.style.setProperty('--glass-rim', borderCol);
  }
}
