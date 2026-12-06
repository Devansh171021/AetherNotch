namespace AetherNotch.App.UI;

public static class ControlCenterHtml
{
    public const string Content = """
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8" />
<style>
  :root {
    --bg: #0f1014;
    --sidebar: #14151a;
    --card: #181920;
    --card-hover: #1e2029;
    --border: rgba(255,255,255,0.075);
    --text: #f3f4f6;
    --muted: #8b90a0;
    --accent: #ef636d;
    --accent-soft: rgba(239,99,109,0.16);
  }
  * { box-sizing: border-box; margin: 0; padding: 0; user-select: none; font-family: 'Segoe UI Variable', 'Segoe UI', system-ui, sans-serif; }
  html, body { width: 100%; height: 100%; background: var(--bg); color: var(--text); overflow: hidden; display: flex; }

  /* Sidebar */
  aside {
    width: 228px; background: var(--sidebar); border-right: 1px solid var(--border);
    display: flex; flex-direction: column; padding: 18px 12px; flex-shrink: 0;
  }
  .brand { display: flex; align-items: center; gap: 10px; padding: 4px 10px 18px; }
  .brand-badge {
    width: 30px; height: 30px; border-radius: 9px; background: var(--accent);
    color: #0b0c10; font-weight: 800; font-size: 15px; display: flex; align-items: center; justify-content: center;
  }
  .brand-title { font-size: 15px; font-weight: 700; letter-spacing: -0.2px; }
  .brand-sub { font-size: 11px; color: var(--muted); }

  .nav-group { font-size: 10.5px; font-weight: 600; color: #646978; padding: 14px 10px 6px; letter-spacing: 0.4px; }
  .nav-btn {
    display: flex; align-items: center; gap: 10px; width: 100%; border: none; background: transparent;
    color: #b4b9c8; padding: 8px 11px; border-radius: 9px; font-size: 12.5px; font-weight: 500;
    cursor: pointer; text-align: left; transition: background 0.15s, color 0.15s; margin-bottom: 2px;
  }
  .nav-btn:hover { background: rgba(255,255,255,0.05); color: #fff; }
  .nav-btn.active { background: var(--accent-soft); color: #fff; font-weight: 600; }
  .nav-btn.active svg { stroke: var(--accent); }
  .nav-btn svg { width: 15px; height: 15px; stroke: #8b90a0; fill: none; stroke-width: 1.9; stroke-linecap: round; stroke-linejoin: round; flex-shrink: 0; }

  .sidebar-footer { margin-top: auto; padding-top: 12px; border-top: 1px solid var(--border); display: flex; flex-direction: column; gap: 6px; }
  .quit-btn {
    width: 100%; border: 1px solid var(--border); background: rgba(255,255,255,0.04); color: #d1d5db;
    padding: 7px 10px; border-radius: 9px; font-size: 12px; font-weight: 600; cursor: pointer;
  }
  .quit-btn:hover { background: rgba(239,68,68,0.18); border-color: rgba(239,68,68,0.45); color: #fff; }

  /* Main Content */
  main { flex: 1; overflow-y: auto; padding: 28px 36px 40px; }
  main::-webkit-scrollbar { width: 6px; }
  main::-webkit-scrollbar-thumb { background: rgba(255,255,255,0.14); border-radius: 99px; }

  .page { display: none; max-width: 720px; }
  .page.active { display: block; animation: fadeIn 0.16s ease; }
  @keyframes fadeIn { from { opacity: 0; transform: translateY(4px); } to { opacity: 1; transform: translateY(0); } }

  h1 { font-size: 22px; font-weight: 700; letter-spacing: -0.3px; }
  .page-sub { font-size: 12.5px; color: var(--muted); margin: 4px 0 22px; }
  .sec-label { font-size: 11px; font-weight: 600; color: var(--muted); margin: 18px 0 8px 2px; }

  /* Grouped Settings Card (Fenn / macOS Settings Style) */
  .group-card { background: var(--card); border: 1px solid var(--border); border-radius: 14px; overflow: hidden; }
  .row {
    display: flex; align-items: center; justify-content: space-between; gap: 16px;
    padding: 13px 16px; border-bottom: 1px solid var(--border);
  }
  .row:last-child { border-bottom: none; }
  .row-info { min-width: 0; }
  .row-title { font-size: 13px; font-weight: 600; color: #f3f4f6; }
  .row-desc { font-size: 11.5px; color: var(--muted); margin-top: 2px; }

  /* iOS-style Animated Toggle Switch */
  .switch { position: relative; width: 40px; height: 22px; flex-shrink: 0; cursor: pointer; }
  .switch input { opacity: 0; width: 0; height: 0; }
  .slider-pill {
    position: absolute; inset: 0; border-radius: 99px; background: rgba(255,255,255,0.14);
    transition: background 0.2s;
  }
  .slider-pill::before {
    content: ""; position: absolute; width: 16px; height: 16px; left: 3px; top: 3px;
    border-radius: 50%; background: #fff; transition: transform 0.22s cubic-bezier(0.22,1.2,0.36,1);
    box-shadow: 0 2px 6px rgba(0,0,0,0.35);
  }
  .switch input:checked + .slider-pill { background: var(--accent); }
  .switch input:checked + .slider-pill::before { transform: translateX(18px); }

  /* Segmented Control */
  .seg { display: inline-flex; background: rgba(255,255,255,0.06); border: 1px solid var(--border); border-radius: 9px; padding: 2px; gap: 2px; }
  .seg button {
    border: none; background: transparent; color: var(--muted); font-size: 11.5px; font-weight: 600;
    padding: 5px 11px; border-radius: 7px; cursor: pointer; transition: all 0.15s;
  }
  .seg button.active { background: rgba(255,255,255,0.13); color: #fff; box-shadow: 0 1px 4px rgba(0,0,0,0.25); }

  /* Range Slider */
  .range-wrap { display: flex; align-items: center; gap: 10px; }
  input[type=range] { accent-color: var(--accent); width: 150px; cursor: pointer; }
  .val-badge { font-size: 11.5px; font-weight: 600; color: var(--muted); min-width: 40px; text-align: right; }

  /* Theme Swatches */
  .swatch-row { display: flex; flex-wrap: wrap; gap: 8px; }
  .swatch {
    border: 1px solid var(--border); background: rgba(255,255,255,0.05); color: #e5e7eb;
    padding: 6px 11px; border-radius: 9px; font-size: 11.5px; font-weight: 600; cursor: pointer;
    display: inline-flex; align-items: center; gap: 6px; transition: all 0.15s;
  }
  .swatch:hover { background: rgba(255,255,255,0.11); }
  .swatch.active { border-color: var(--accent); background: var(--accent-soft); color: #fff; }
  .dot { width: 9px; height: 9px; border-radius: 50%; }

  /* Live Preview Box */
  .preview-stage {
    background: radial-gradient(circle at 25% 20%, rgba(239,99,109,0.22), transparent 55%),
                radial-gradient(circle at 80% 80%, rgba(56,189,248,0.18), transparent 55%),
                #121319;
    border: 1px solid var(--border); border-radius: 16px; padding: 20px; margin-bottom: 16px;
    display: flex; align-items: center; justify-content: center; gap: 12px;
  }
  .mini-tile {
    width: 96px; height: 76px; border-radius: 14px; background: rgba(20,22,28,0.78);
    border: 1px solid rgba(255,255,255,0.12); display: flex; flex-direction: column;
    align-items: center; justify-content: center; gap: 6px; font-size: 11px; color: #d1d5db;
    box-shadow: 0 10px 28px rgba(0,0,0,0.45);
  }

  /* Grid Cards (Widgets & Plugins) */
  .grid-cards { display: grid; grid-template-columns: repeat(auto-fill, minmax(210px, 1fr)); gap: 12px; }
  .item-card {
    background: var(--card); border: 1px solid var(--border); border-radius: 14px; padding: 14px;
    display: flex; flex-direction: column; justify-content: space-between; gap: 10px;
    transition: border-color 0.18s;
  }
  .item-card.active { border-color: var(--accent); }
  .item-cat { font-size: 10px; font-weight: 700; letter-spacing: 0.8px; color: var(--accent); text-transform: uppercase; }
  .item-name { font-size: 14px; font-weight: 700; margin-top: 2px; }
  .item-desc { font-size: 11.5px; color: var(--muted); line-height: 1.4; }
  .btn-primary {
    border: none; background: var(--accent); color: #0b0c10; font-weight: 700; font-size: 11.5px;
    padding: 7px 12px; border-radius: 9px; cursor: pointer;
  }
  .btn-ghost {
    border: 1px solid var(--border); background: rgba(255,255,255,0.06); color: #e5e7eb; font-weight: 600;
    font-size: 11.5px; padding: 7px 12px; border-radius: 9px; cursor: pointer;
  }
  .btn-ghost:hover { background: rgba(255,255,255,0.12); }

  /* Keycaps */
  .kbd {
    display: inline-block; padding: 3px 8px; border-radius: 6px; font-size: 11px; font-weight: 600;
    background: rgba(255,255,255,0.08); border: 1px solid rgba(255,255,255,0.14); color: #f3f4f6;
  }
</style>
</head>
<body>
  <aside>
    <div class="brand">
      <div class="brand-badge">A</div>
      <div>
        <div class="brand-title">AetherNotch</div>
        <div class="brand-sub">v3.0 • Open Source</div>
      </div>
    </div>

    <div class="nav-group">Notch</div>
    <button class="nav-btn active" data-page="general"><svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="3"/><path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 0 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 0 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 0 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 0 1 0-4h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 0 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 0 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 0 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9c.26.6.85 1 1.51 1H21a2 2 0 0 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1z"/></svg>General</button>
    <button class="nav-btn" data-page="appearance"><svg viewBox="0 0 24 24"><circle cx="13.5" cy="6.5" r=".5"/><circle cx="17.5" cy="10.5" r=".5"/><circle cx="8.5" cy="7.5" r=".5"/><circle cx="6.5" cy="12.5" r=".5"/><path d="M12 2C6.5 2 2 6.5 2 12s4.5 10 10 10c.9 0 1.6-.7 1.6-1.6 0-.4-.2-.8-.4-1.1-.3-.3-.4-.7-.4-1.1 0-.9.7-1.6 1.6-1.6H16c3.3 0 6-2.7 6-6 0-4.9-4.5-8.6-10-8.6z"/></svg>Appearance</button>
    <button class="nav-btn" data-page="motion"><svg viewBox="0 0 24 24"><path d="M2 12c3-7 6 7 9 0s6 7 11-2"/></svg>Motion</button>
    <button class="nav-btn" data-page="shortcuts"><svg viewBox="0 0 24 24"><rect x="2" y="6" width="20" height="12" rx="2"/><path d="M6 10h.01M10 10h.01M14 10h.01M18 10h.01M8 14h8"/></svg>Shortcuts</button>

    <div class="nav-group">Windows customization</div>
    <button class="nav-btn" data-page="widgets"><svg viewBox="0 0 24 24"><rect x="3" y="3" width="7" height="7" rx="1.5"/><rect x="14" y="3" width="7" height="7" rx="1.5"/><rect x="3" y="14" width="7" height="7" rx="1.5"/><rect x="14" y="14" width="7" height="7" rx="1.5"/></svg>Widgets</button>
    <button class="nav-btn" data-page="taskbar"><svg viewBox="0 0 24 24"><rect x="2" y="15" width="20" height="6" rx="2"/><path d="M6 18h2M11 18h2M16 18h2"/></svg>Taskbar</button>
    <button class="nav-btn" data-page="plugins"><svg viewBox="0 0 24 24"><path d="M12 2v4M12 18v4M4.93 4.93l2.83 2.83M16.24 16.24l2.83 2.83M2 12h4M18 12h4"/></svg>Plugins</button>
    <button class="nav-btn" data-page="about"><svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="10"/><path d="M12 16v-4M12 8h.01"/></svg>About</button>

    <div class="sidebar-footer">
      <div style="font-size:10.5px;color:#646978;text-align:center">Closing hides to System Tray</div>
      <button class="quit-btn" onclick="send({cmd:'quit'})">Quit AetherNotch</button>
    </div>
  </aside>

  <main>
    <!-- GENERAL -->
    <section id="page-general" class="page active">
      <h1>General</h1>
      <div class="page-sub">Choose which modules run and how the notch behaves on your desktop.</div>

      <div class="sec-label">Notch</div>
      <div class="group-card">
        <div class="row">
          <div class="row-info"><div class="row-title">Dynamic Island &amp; Bento Hub</div><div class="row-desc">Show the interactive pill and hover Bento Hub at the top edge</div></div>
          <label class="switch"><input id="chk-island" type="checkbox" onchange="setOpt('EnableDynamicIsland',this.checked)"><span class="slider-pill"></span></label>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Compact notch when maximized</div><div class="row-desc">Slides flush to the top edge so it never covers browser tabs</div></div>
          <label class="switch"><input id="chk-max" type="checkbox" onchange="setOpt('ShrinkOnMaximized',this.checked)"><span class="slider-pill"></span></label>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Expand on desktop</div><div class="row-desc">Automatically opens the full Bento Hub when viewing the desktop</div></div>
          <label class="switch"><input id="chk-desk" type="checkbox" onchange="setOpt('ExpandOnDesktop',this.checked)"><span class="slider-pill"></span></label>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Compact notch shape</div><div class="row-desc">Shape used while a window is maximized</div></div>
          <div class="seg" id="seg-shape">
            <button data-val="macos" onclick="setShape('macos')">Notch</button>
            <button data-val="slim" onclick="setShape('slim')">Slim</button>
            <button data-val="trapezoid" onclick="setShape('trapezoid')">Angled</button>
            <button data-val="mini" onclick="setShape('mini')">Mini Pill</button>
          </div>
        </div>
      </div>

      <div class="sec-label">Windows</div>
      <div class="group-card">
        <div class="row">
          <div class="row-info"><div class="row-title">Hide in fullscreen</div><div class="row-desc">Step aside when a game or video runs in fullscreen</div></div>
          <label class="switch"><input id="chk-fs" type="checkbox" onchange="setOpt('HideOnFullscreen',this.checked)"><span class="slider-pill"></span></label>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Universal Launcher (Alt+Space)</div><div class="row-desc">Quick search and instant math evaluation anywhere</div></div>
          <label class="switch"><input id="chk-launch" type="checkbox" onchange="setOpt('EnableLauncher',this.checked)"><span class="slider-pill"></span></label>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Launch at startup</div><div class="row-desc">Start AetherNotch automatically when you sign in to Windows</div></div>
          <label class="switch"><input id="chk-start" type="checkbox" onchange="setOpt('LaunchAtStartup',this.checked)"><span class="slider-pill"></span></label>
        </div>
      </div>
    </section>

    <!-- APPEARANCE -->
    <section id="page-appearance" class="page">
      <h1>Appearance</h1>
      <div class="page-sub">Theme accent, soft colorways, and frosted glass feel.</div>

      <div class="preview-stage">
        <div class="mini-tile"><span style="color:var(--accent);font-size:18px">♪</span><span>Now playing</span></div>
        <div class="mini-tile"><span style="color:var(--accent);font-size:18px">⌘</span><span>Clipboard</span></div>
        <div class="mini-tile"><span style="color:var(--accent);font-size:18px">◷</span><span>Timer</span></div>
      </div>

      <div class="sec-label">Theme &amp; Accent</div>
      <div class="group-card">
        <div class="row">
          <div class="row-info"><div class="row-title">Wallpaper-adaptive accent</div><div class="row-desc">Automatically samples the dominant vibrant color from your wallpaper</div></div>
          <button class="btn-primary" onclick="send({cmd:'wallpaperAccent'})">Sample Wallpaper</button>
        </div>
        <div class="row" style="flex-direction:column;align-items:flex-start;gap:10px">
          <div class="row-info"><div class="row-title">Theme presets</div><div class="row-desc">Curated dark, soft pastel, and light glass themes</div></div>
          <div class="swatch-row" id="theme-swatches"></div>
        </div>
      </div>
    </section>

    <!-- MOTION -->
    <section id="page-motion" class="page">
      <h1>Motion</h1>
      <div class="page-sub">How the notch opens, closes, and responds to scroll and hover.</div>

      <div class="preview-stage" style="flex-direction:column;gap:8px">
        <div style="font-size:11px;color:var(--muted);align-self:flex-start">Spring response curve</div>
        <svg width="100%" height="90" viewBox="0 0 360 90">
          <line x1="0" y1="22" x2="360" y2="22" stroke="rgba(255,255,255,0.12)" stroke-dasharray="4 4"/>
          <path id="spring-path" d="M0,84 C55,84 85,10 135,16 C185,22 220,22 360,22" fill="none" stroke="var(--accent)" stroke-width="2.5"/>
        </svg>
      </div>

      <div class="group-card">
        <div class="row">
          <div class="row-info"><div class="row-title">Animation feel</div><div class="row-desc">Smooth settles cleanly, Spring overshoots gently, Bouncy adds snap</div></div>
          <div class="seg" id="seg-motion">
            <button data-val="smooth" onclick="setMotion('smooth')">Smooth</button>
            <button data-val="spring" onclick="setMotion('spring')">Spring</button>
            <button data-val="bouncy" onclick="setMotion('bouncy')">Bouncy</button>
          </div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Scroll wheel tab switching</div><div class="row-desc">Scroll over the expanded island to cycle tabs (Shift+Scroll adjusts volume)</div></div>
          <span class="kbd">Always On</span>
        </div>
      </div>
    </section>

    <!-- SHORTCUTS -->
    <section id="page-shortcuts" class="page">
      <h1>Shortcuts</h1>
      <div class="page-sub">Global hotkeys that open the notch and screen tools from anywhere.</div>
      <div class="group-card">
        <div class="row"><div class="row-info"><div class="row-title">Pin / unpin Bento Hub</div><div class="row-desc">Keep the expanded island open while working</div></div><div><span class="kbd">Ctrl</span> + <span class="kbd">Alt</span> + <span class="kbd">N</span></div></div>
        <div class="row"><div class="row-info"><div class="row-title">Universal Search &amp; Math</div><div class="row-desc">Launch apps or evaluate math instantly</div></div><div><span class="kbd">Alt</span> + <span class="kbd">Space</span></div></div>
        <div class="row"><div class="row-info"><div class="row-title">Color Picker (Loupe)</div><div class="row-desc">Inspect any pixel in HEX, RGB, or HSL</div></div><div><span class="kbd">Ctrl</span> + <span class="kbd">Alt</span> + <span class="kbd">P</span></div></div>
        <div class="row"><div class="row-info"><div class="row-title">Draw on Screen</div><div class="row-desc">Pen, highlighter, and eraser across all monitors</div></div><div><span class="kbd">Ctrl</span> + <span class="kbd">Alt</span> + <span class="kbd">D</span></div></div>
        <div class="row"><div class="row-info"><div class="row-title">OCR Text Extractor</div><div class="row-desc">Offline Windows OCR from any screen region</div></div><div><span class="kbd">Ctrl</span> + <span class="kbd">Alt</span> + <span class="kbd">T</span></div></div>
      </div>
    </section>

    <!-- WIDGETS STUDIO -->
    <section id="page-widgets" class="page">
      <div style="display:flex;justify-content:space-between;align-items:flex-end;margin-bottom:18px">
        <div>
          <h1>Widgets</h1>
          <div class="page-sub" style="margin-bottom:0">Clocks, telemetry, audio-reactive rings, and to-do cards on your wallpaper layer.</div>
        </div>
        <div style="display:flex;gap:8px;align-items:center">
          <label class="switch" title="Lock positions"><input id="chk-lockw" type="checkbox" onchange="setOpt('WidgetsLocked',this.checked)"><span class="slider-pill"></span></label>
          <span style="font-size:11.5px;color:var(--muted);margin-right:6px">Lock</span>
          <button class="btn-ghost" onclick="send({cmd:'openWidgetsFolder'})">Open Folder</button>
        </div>
      </div>
      <div class="grid-cards" id="widgets-grid"></div>
    </section>

    <!-- TASKBAR STUDIO -->
    <section id="page-taskbar" class="page">
      <h1>Taskbar</h1>
      <div class="page-sub">A glass replacement taskbar with real app icons, Quick Settings, and per-app scroll volume.</div>
      <div class="group-card">
        <div class="row">
          <div class="row-info"><div class="row-title">AetherNotch Taskbar</div><div class="row-desc">Off by default — enable a floating glass taskbar</div></div>
          <label class="switch"><input id="chk-tb" type="checkbox" onchange="setOpt('EnableCustomTaskbar',this.checked)"><span class="slider-pill"></span></label>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Style</div><div class="row-desc">Three floating glass islands, centered dock, or full-width bar</div></div>
          <div class="seg" id="seg-tbstyle">
            <button data-val="islands" onclick="setTb('TaskbarStyle','islands')">Islands</button>
            <button data-val="dock" onclick="setTb('TaskbarStyle','dock')">Dock</button>
            <button data-val="full" onclick="setTb('TaskbarStyle','full')">Full</button>
          </div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Position</div><div class="row-desc">Anchor at the bottom or top edge</div></div>
          <div class="seg" id="seg-tbedge">
            <button data-val="bottom" onclick="setTb('TaskbarEdge','bottom')">Bottom</button>
            <button data-val="top" onclick="setTb('TaskbarEdge','top')">Top</button>
          </div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Height</div><div class="row-desc">Bar height in pixels</div></div>
          <div class="range-wrap"><input id="sld-tbh" type="range" min="36" max="64" oninput="setTbSlider('TaskbarHeight',this.value,'lbl-tbh','px')"><span id="lbl-tbh" class="val-badge">48px</span></div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Corner radius</div><div class="row-desc">Roundness of floating pills</div></div>
          <div class="range-wrap"><input id="sld-tbr" type="range" min="0" max="24" oninput="setTbSlider('TaskbarCornerRadius',this.value,'lbl-tbr','px')"><span id="lbl-tbr" class="val-badge">16px</span></div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Opacity</div><div class="row-desc">Glass translucency</div></div>
          <div class="range-wrap"><input id="sld-tbo" type="range" min="40" max="100" oninput="setTbSlider('TaskbarOpacity',this.value,'lbl-tbo','%')"><span id="lbl-tbo" class="val-badge">94%</span></div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Hide Windows taskbar</div><div class="row-desc">Automatically restored whenever AetherNotch closes</div></div>
          <label class="switch"><input id="chk-hidenative" type="checkbox" onchange="setOpt('HideNativeTaskbar',this.checked)"><span class="slider-pill"></span></label>
        </div>
      </div>
    </section>

    <!-- PLUGINS -->
    <section id="page-plugins" class="page">
      <div style="display:flex;justify-content:space-between;align-items:flex-end;margin-bottom:18px">
        <div>
          <h1>Plugins</h1>
          <div class="page-sub" style="margin-bottom:0">Open stdio JSON plugins from GitHub with explicit permission badges.</div>
        </div>
        <div style="display:flex;gap:8px">
          <button class="btn-ghost" onclick="send({cmd:'refreshPlugins'})">Refresh</button>
          <button class="btn-ghost" onclick="send({cmd:'openPluginsFolder'})">Open Folder</button>
        </div>
      </div>
      <div class="grid-cards" id="plugins-grid"></div>
    </section>

    <!-- ABOUT -->
    <section id="page-about" class="page">
      <h1>About</h1>
      <div class="page-sub">100% free, local-first, MIT open-source Windows desktop suite.</div>
      <div class="group-card">
        <div class="row">
          <div class="row-info"><div class="row-title">AetherNotch v3.0.0</div><div class="row-desc">Built by Devansh • Zero account, zero telemetry, zero paywall</div></div>
          <button class="btn-ghost" onclick="send({cmd:'openGithub'})">GitHub Repo</button>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Quit AetherNotch</div><div class="row-desc">Closes the island, widgets, and restores the Windows taskbar</div></div>
          <button class="quit-btn" style="width:auto;padding:7px 16px" onclick="send({cmd:'quit'})">Quit</button>
        </div>
      </div>
    </section>
  </main>

<script>
const send = obj => window.chrome?.webview?.postMessage(JSON.stringify(obj));

document.querySelectorAll('.nav-btn').forEach(b => {
  b.addEventListener('click', () => {
    document.querySelectorAll('.nav-btn').forEach(x => x.classList.remove('active'));
    document.querySelectorAll('.page').forEach(p => p.classList.remove('active'));
    b.classList.add('active');
    document.getElementById('page-' + b.dataset.page).classList.add('active');
  });
});

function setOpt(key, val) { send({ cmd: 'setOpt', key, val }); }
function setShape(val) { markSeg('seg-shape', val); setOpt('CompactNotchShape', val); }
function setMotion(val) {
  markSeg('seg-motion', val);
  setOpt('MotionStyle', val);
  const paths = {
    smooth: 'M0,84 C70,84 120,22 360,22',
    spring: 'M0,84 C55,84 85,10 135,16 C185,22 220,22 360,22',
    bouncy: 'M0,84 C45,84 65,4 115,12 C150,32 185,16 230,22 L360,22'
  };
  document.getElementById('spring-path').setAttribute('d', paths[val] || paths.spring);
}
function setTb(key, val) {
  if (key === 'TaskbarStyle') markSeg('seg-tbstyle', val);
  if (key === 'TaskbarEdge') markSeg('seg-tbedge', val);
  setOpt(key, val);
}
function setTbSlider(key, val, lblId, suffix) {
  document.getElementById(lblId).textContent = Math.round(val) + suffix;
  setOpt(key, Number(val));
}
function markSeg(segId, val) {
  document.querySelectorAll('#' + segId + ' button').forEach(b => b.classList.toggle('active', b.dataset.val === val));
}

const themes = [
  ['obsidian','Obsidian','#38bdf8'],['graphite','Graphite','#60a5fa'],['slate','Slate','#38bdf8'],
  ['nord','Nord','#88c0d0'],['evergreen','Evergreen','#34d399'],['espresso','Espresso','#f59e0b'],
  ['plum','Plum','#c084fc'],['rose','Rosé','#fb7185'],['lavender','Lavender','#a78bfa'],
  ['sakura','Sakura','#ec4899'],['porcelain','Porcelain','#2563eb']
];

window.hydrateState = state => {
  const c = state.config;
  document.documentElement.style.setProperty('--accent', state.accentHex || '#38bdf8');
  document.getElementById('chk-island').checked = !!c.EnableDynamicIsland;
  document.getElementById('chk-max').checked = !!c.ShrinkOnMaximized;
  document.getElementById('chk-desk').checked = !!c.ExpandOnDesktop;
  document.getElementById('chk-fs').checked = !!c.HideOnFullscreen;
  document.getElementById('chk-launch').checked = !!c.EnableLauncher;
  document.getElementById('chk-start').checked = !!c.LaunchAtStartup;
  document.getElementById('chk-lockw').checked = !!c.WidgetsLocked;
  document.getElementById('chk-tb').checked = !!c.EnableCustomTaskbar;
  document.getElementById('chk-hidenative').checked = !!c.HideNativeTaskbar;

  markSeg('seg-shape', c.CompactNotchShape || 'macos');
  markSeg('seg-motion', c.MotionStyle || 'spring');
  markSeg('seg-tbstyle', c.TaskbarStyle || 'islands');
  markSeg('seg-tbedge', c.TaskbarEdge || 'bottom');

  document.getElementById('sld-tbh').value = c.TaskbarHeight;
  document.getElementById('lbl-tbh').textContent = Math.round(c.TaskbarHeight) + 'px';
  document.getElementById('sld-tbr').value = c.TaskbarCornerRadius;
  document.getElementById('lbl-tbr').textContent = Math.round(c.TaskbarCornerRadius) + 'px';
  document.getElementById('sld-tbo').value = c.TaskbarOpacity;
  document.getElementById('lbl-tbo').textContent = Math.round(c.TaskbarOpacity) + '%';

  const sw = document.getElementById('theme-swatches');
  sw.innerHTML = '';
  themes.forEach(([key, name, col]) => {
    const btn = document.createElement('button');
    btn.className = 'swatch' + (c.ThemePreset === key ? ' active' : '');
    btn.innerHTML = `<span class="dot" style="background:${col}"></span>${name}`;
    btn.onclick = () => send({ cmd: 'setTheme', key });
    sw.appendChild(btn);
  });

  const wg = document.getElementById('widgets-grid');
  wg.innerHTML = '';
  (state.widgets || []).forEach(w => {
    const card = document.createElement('div');
    card.className = 'item-card' + (w.active ? ' active' : '');
    card.innerHTML = `<div><div class="item-cat">${w.category}</div><div class="item-name">${w.name}</div><div class="item-desc">${w.description}</div></div>
      <button class="${w.active ? 'btn-ghost' : 'btn-primary'}" onclick="send({cmd:'toggleWidget',id:'${w.id}'})">${w.active ? 'Remove from Desktop' : 'Add to Desktop'}</button>`;
    wg.appendChild(card);
  });

  const pg = document.getElementById('plugins-grid');
  pg.innerHTML = '';
  (state.plugins || []).forEach(p => {
    const card = document.createElement('div');
    card.className = 'item-card' + (p.installed ? ' active' : '');
    card.innerHTML = `<div><div class="item-cat">${p.category} • v${p.version}</div><div class="item-name">${p.name}</div><div class="item-desc">By ${p.author} • Perms: ${p.perms}</div></div>
      <button class="${p.installed ? 'btn-ghost' : 'btn-primary'}" onclick="send({cmd:'installPlugin',id:'${p.id}'})">${p.installed ? 'Installed ✓' : 'Install Plugin'}</button>`;
    pg.appendChild(card);
  });
};

send({ cmd: 'ready' });
</script>
</body>
</html>
""";
}
