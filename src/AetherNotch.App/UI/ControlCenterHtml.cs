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
    --border: rgba(255,255,255,0.075);
    --text: #f3f4f6;
    --muted: #8b90a0;
    --accent: #f27a2e;
    --accent-soft: rgba(242,122,46,0.16);
  }
  * { box-sizing: border-box; margin: 0; padding: 0; user-select: none; font-family: 'Segoe UI Variable', 'Segoe UI', system-ui, sans-serif; }
  html, body { width: 100%; height: 100%; background: var(--bg); color: var(--text); overflow: hidden; display: flex; }

  aside {
    width: 232px; background: var(--sidebar); border-right: 1px solid var(--border);
    display: flex; flex-direction: column; padding: 18px 12px; flex-shrink: 0;
  }
  .brand { display: flex; align-items: center; gap: 11px; padding: 4px 8px 18px; }
  .brand-img { width: 34px; height: 34px; border-radius: 9px; object-fit: cover; box-shadow: 0 4px 12px rgba(0,0,0,0.45); }
  .brand-title { font-size: 15px; font-weight: 700; letter-spacing: -0.2px; }
  .brand-sub { font-size: 11px; color: var(--muted); }

  .nav-group { font-size: 10.5px; font-weight: 600; color: #646978; padding: 14px 10px 6px; letter-spacing: 0.4px; text-transform: uppercase; }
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

  main { flex: 1; overflow-y: auto; padding: 26px 36px 48px; }
  main::-webkit-scrollbar { width: 6px; }
  main::-webkit-scrollbar-thumb { background: rgba(255,255,255,0.14); border-radius: 99px; }

  .page { display: none; max-width: 740px; }
  .page.active { display: block; animation: fadeIn 0.16s ease; }
  @keyframes fadeIn { from { opacity: 0; transform: translateY(4px); } to { opacity: 1; transform: translateY(0); } }

  h1 { font-size: 22px; font-weight: 700; letter-spacing: -0.3px; }
  .page-sub { font-size: 12.5px; color: var(--muted); margin: 4px 0 20px; }
  .sec-label { font-size: 11px; font-weight: 600; color: var(--muted); margin: 18px 0 8px 2px; text-transform: uppercase; letter-spacing: 0.4px; }

  .group-card { background: var(--card); border: 1px solid var(--border); border-radius: 14px; overflow: hidden; }
  .row {
    display: flex; align-items: center; justify-content: space-between; gap: 16px;
    padding: 12px 16px; border-bottom: 1px solid var(--border);
  }
  .row:last-child { border-bottom: none; }
  .row-info { min-width: 0; }
  .row-title { font-size: 13px; font-weight: 600; color: #f3f4f6; }
  .row-desc { font-size: 11.5px; color: var(--muted); margin-top: 2px; }

  .switch { position: relative; width: 40px; height: 22px; flex-shrink: 0; cursor: pointer; }
  .switch input { opacity: 0; width: 0; height: 0; }
  .slider-pill { position: absolute; inset: 0; border-radius: 99px; background: rgba(255,255,255,0.14); transition: background 0.2s; }
  .slider-pill::before {
    content: ""; position: absolute; width: 16px; height: 16px; left: 3px; top: 3px;
    border-radius: 50%; background: #fff; transition: transform 0.22s cubic-bezier(0.22,1.2,0.36,1);
    box-shadow: 0 2px 6px rgba(0,0,0,0.35);
  }
  .switch input:checked + .slider-pill { background: var(--accent); }
  .switch input:checked + .slider-pill::before { transform: translateX(18px); }

  .seg { display: inline-flex; background: rgba(255,255,255,0.06); border: 1px solid var(--border); border-radius: 9px; padding: 2px; gap: 2px; flex-shrink: 0; }
  .seg button {
    border: none; background: transparent; color: var(--muted); font-size: 11.5px; font-weight: 600;
    padding: 5px 10px; border-radius: 7px; cursor: pointer; transition: all 0.15s;
  }
  .seg button.active { background: rgba(255,255,255,0.14); color: #fff; box-shadow: 0 1px 4px rgba(0,0,0,0.25); }

  .range-wrap { display: flex; align-items: center; gap: 10px; flex-shrink: 0; }
  input[type=range] { accent-color: var(--accent); width: 145px; cursor: pointer; }
  input[type=color] { width: 32px; height: 26px; border: 1px solid var(--border); border-radius: 7px; background: transparent; cursor: pointer; }
  .val-badge { font-size: 11.5px; font-weight: 600; color: var(--muted); min-width: 48px; text-align: right; }

  .swatch-row { display: flex; flex-wrap: wrap; gap: 7px; }
  .swatch {
    border: 1px solid var(--border); background: rgba(255,255,255,0.05); color: #e5e7eb;
    padding: 6px 10px; border-radius: 9px; font-size: 11.5px; font-weight: 600; cursor: pointer;
    display: inline-flex; align-items: center; gap: 6px; transition: all 0.15s;
  }
  .swatch:hover { background: rgba(255,255,255,0.11); }
  .swatch.active { border-color: var(--accent); background: var(--accent-soft); color: #fff; }
  .dot { width: 9px; height: 9px; border-radius: 50%; }

  /* Live Interactive Notch Preview */
  .preview-stage {
    background: radial-gradient(circle at 25% 20%, rgba(242,122,46,0.22), transparent 55%),
                radial-gradient(circle at 80% 80%, rgba(56,189,248,0.18), transparent 55%),
                #121319;
    border: 1px solid var(--border); border-radius: 16px; padding: 18px 20px 22px; margin-bottom: 16px;
    display: flex; flex-direction: column; align-items: center; gap: 14px;
  }
  .preview-notch {
    display: flex; align-items: center; justify-content: space-between; padding: 0 14px;
    background: rgba(16,17,22,0.88); border: 1px solid rgba(242,122,46,0.45);
    color: #fff; font-size: 12px; font-weight: 600; transition: all 0.2s ease;
    box-shadow: 0 12px 28px rgba(0,0,0,0.5);
  }
  .viz-bars { display: inline-flex; align-items: flex-end; gap: 2px; height: 14px; }
  .viz-bars span { width: 3px; border-radius: 2px; background: var(--accent); animation: bounce 0.9s infinite ease-in-out; }
  .viz-bars span:nth-child(2) { animation-delay: 0.15s; height: 12px; }
  .viz-bars span:nth-child(3) { animation-delay: 0.3s; height: 8px; }
  .viz-bars span:nth-child(4) { animation-delay: 0.45s; height: 14px; }
  @keyframes bounce { 0%,100% { height: 4px; } 50% { height: 14px; } }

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
  .btn-primary { border: none; background: var(--accent); color: #0b0c10; font-weight: 700; font-size: 11.5px; padding: 7px 12px; border-radius: 9px; cursor: pointer; }
  .btn-ghost { border: 1px solid var(--border); background: rgba(255,255,255,0.06); color: #e5e7eb; font-weight: 600; font-size: 11.5px; padding: 7px 12px; border-radius: 9px; cursor: pointer; }
  .btn-ghost:hover { background: rgba(255,255,255,0.12); }

  .kbd { display: inline-block; padding: 3px 8px; border-radius: 6px; font-size: 11px; font-weight: 600; background: rgba(255,255,255,0.08); border: 1px solid rgba(255,255,255,0.14); color: #f3f4f6; }
  .about-banner { width: 100%; max-width: 360px; border-radius: 14px; border: 1px solid var(--border); margin-bottom: 14px; box-shadow: 0 10px 28px rgba(0,0,0,0.45); }
</style>
</head>
<body>
  <aside>
    <div class="brand">
      <img class="brand-img" src="data:image/png;base64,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" alt="AetherNotch" />
      <div>
        <div class="brand-title">AetherNotch</div>
        <div class="brand-sub">v3.1 • Open Source</div>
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
      <div class="page-sub">Control how AetherNotch opens, closes, and reacts to your desktop and apps.</div>

      <div class="sec-label">Notch Behavior</div>
      <div class="group-card">
        <div class="row">
          <div class="row-info"><div class="row-title">Dynamic Island &amp; Bento Hub</div><div class="row-desc">Show the interactive pill and hover Bento Hub at the top edge</div></div>
          <label class="switch"><input id="chk-island" type="checkbox" onchange="setOpt('EnableDynamicIsland',this.checked)"><span class="slider-pill"></span></label>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Hover to open</div><div class="row-desc">Automatically expand the notch when your cursor touches it</div></div>
          <label class="switch"><input id="chk-hover" type="checkbox" onchange="setOpt('HoverToOpen',this.checked)"><span class="slider-pill"></span></label>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Hover open delay</div><div class="row-desc">Wait time before expanding so accidental passes don't trigger it</div></div>
          <div class="range-wrap"><input id="rng-hdelay" type="range" min="0" max="500" step="20" oninput="val('v-hdelay',this.value+' ms');setOpt('HoverOpenDelayMs',+this.value)"><span id="v-hdelay" class="val-badge">100 ms</span></div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Auto-close on mouse leave</div><div class="row-desc">Collapse the Bento Hub when your cursor moves away</div></div>
          <label class="switch"><input id="chk-autoclose" type="checkbox" onchange="setOpt('AutoCloseOnLeave',this.checked)"><span class="slider-pill"></span></label>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Close delay</div><div class="row-desc">Grace period before collapsing after the cursor leaves</div></div>
          <div class="range-wrap"><input id="rng-cdelay" type="range" min="0" max="1000" step="20" oninput="val('v-cdelay',this.value+' ms');setOpt('CloseDelayMs',+this.value)"><span id="v-cdelay" class="val-badge">260 ms</span></div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Scroll wheel switches tabs</div><div class="row-desc">Scroll anywhere over the expanded island to cycle tabs (Shift+Scroll for volume)</div></div>
          <label class="switch"><input id="chk-scroll" type="checkbox" onchange="setOpt('ScrollSwitchesTabs',this.checked)"><span class="slider-pill"></span></label>
        </div>
      </div>

      <div class="sec-label">Window Awareness</div>
      <div class="group-card">
        <div class="row">
          <div class="row-info"><div class="row-title">Compact notch when maximized</div><div class="row-desc">Slides flush to the top edge so it never covers browser tabs</div></div>
          <label class="switch"><input id="chk-max" type="checkbox" onchange="setOpt('ShrinkOnMaximized',this.checked)"><span class="slider-pill"></span></label>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Expand on desktop</div><div class="row-desc">Automatically opens the full Bento Hub when viewing the desktop</div></div>
          <label class="switch"><input id="chk-desk" type="checkbox" onchange="setOpt('ExpandOnDesktop',this.checked)"><span class="slider-pill"></span></label>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Hide in fullscreen</div><div class="row-desc">Step aside completely when a game or video runs in fullscreen</div></div>
          <label class="switch"><input id="chk-fs" type="checkbox" onchange="setOpt('HideOnFullscreen',this.checked)"><span class="slider-pill"></span></label>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Target display</div><div class="row-desc">Choose which monitor hosts the notch</div></div>
          <div class="seg" id="seg-mon">
            <button data-val="primary" onclick="setOpt('TargetMonitor','primary')">Primary</button>
            <button data-val="cursor" onclick="setOpt('TargetMonitor','cursor')">Active Cursor</button>
          </div>
        </div>
      </div>

      <div class="sec-label">System &amp; Privacy</div>
      <div class="group-card">
        <div class="row">
          <div class="row-info"><div class="row-title">System HUD notifications</div><div class="row-desc">Show live pill banners for clipboard copies, USB devices, and Caps/Num Lock</div></div>
          <label class="switch"><input id="chk-hud" type="checkbox" onchange="setOpt('ShowSystemHud',this.checked)"><span class="slider-pill"></span></label>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Privacy indicator dots</div><div class="row-desc">Display orange/green dots when your microphone or camera is active</div></div>
          <label class="switch"><input id="chk-priv" type="checkbox" onchange="setOpt('ShowPrivacyDots',this.checked)"><span class="slider-pill"></span></label>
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
      <div class="page-sub">Customize notch shape, dimensions, glass opacity, themes, and visualizers with live preview.</div>

      <div class="preview-stage">
        <div id="live-notch" class="preview-notch" style="width:240px;height:34px;border-radius:17px;">
          <span style="display:inline-flex;align-items:center;gap:6px"><span style="width:7px;height:7px;border-radius:50%;background:var(--accent)"></span>AetherNotch</span>
          <span id="live-viz" class="viz-bars"><span></span><span></span><span></span><span></span></span>
          <span style="font-size:11px;color:var(--muted)">12:45</span>
        </div>
        <div style="font-size:11px;color:var(--muted)">Live Notch Preview • Adjust sliders below to update in real time</div>
      </div>

      <div class="sec-label">Theme &amp; Accent</div>
      <div class="group-card">
        <div class="row" style="flex-direction:column;align-items:stretch;gap:10px">
          <div style="display:flex;justify-content:space-between;align-items:center">
            <div class="row-title">Colorway Presets</div>
            <div style="display:flex;gap:8px;align-items:center">
              <input id="clr-accent" type="color" value="#f27a2e" title="Pick custom accent color" onchange="setOpt('CustomAccentHex',this.value)">
              <button class="btn-ghost" onclick="send({cmd:'wallpaperAccent'})">Wallpaper Adaptive</button>
            </div>
          </div>
          <div class="swatch-row" id="swatch-row"></div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Border accent glow</div><div class="row-desc">Subtle tinted rim around the notch and floating pills</div></div>
          <label class="switch"><input id="chk-glow" type="checkbox" onchange="setOpt('ShowBorderGlow',this.checked)"><span class="slider-pill"></span></label>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">OBS / screen-recording safe glass</div><div class="row-desc">Switch to solid high-contrast glass so captures never flicker</div></div>
          <label class="switch"><input id="chk-obs" type="checkbox" onchange="setOpt('ObsSafeGlass',this.checked)"><span class="slider-pill"></span></label>
        </div>
      </div>

      <div class="sec-label">Shape &amp; Dimensions</div>
      <div class="group-card">
        <div class="row">
          <div class="row-info"><div class="row-title">Compact notch shape</div><div class="row-desc">Shape used when a window is maximized</div></div>
          <div class="seg" id="seg-shape">
            <button data-val="macos" onclick="setOpt('CompactNotchShape','macos')">Notch</button>
            <button data-val="slim" onclick="setOpt('CompactNotchShape','slim')">Slim</button>
            <button data-val="trapezoid" onclick="setOpt('CompactNotchShape','trapezoid')">Angled</button>
            <button data-val="mini" onclick="setOpt('CompactNotchShape','mini')">Mini Pill</button>
          </div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Glass opacity</div><div class="row-desc">Background translucency of the notch surface</div></div>
          <div class="range-wrap"><input id="rng-opac" type="range" min="40" max="100" oninput="val('v-opac',this.value+'%');setOpt('GlassOpacity',+this.value)"><span id="v-opac" class="val-badge">88%</span></div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Corner radius</div><div class="row-desc">Roundness of the expanded hub and pill edges</div></div>
          <div class="range-wrap"><input id="rng-rad" type="range" min="8" max="32" oninput="val('v-rad',this.value+' px');setOpt('NotchCornerRadius',+this.value)"><span id="v-rad" class="val-badge">22 px</span></div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Idle pill size</div><div class="row-desc">Width and height of the resting Dynamic Island pill</div></div>
          <div class="range-wrap">
            <input id="rng-pw" type="range" min="180" max="340" step="4" style="width:95px" oninput="val('v-pw',this.value+'w');setOpt('NotchPillWidth',+this.value)"><span id="v-pw" class="val-badge" style="min-width:38px">240w</span>
            <input id="rng-ph" type="range" min="28" max="46" step="2" style="width:75px" oninput="val('v-ph',this.value+'h');setOpt('NotchPillHeight',+this.value)"><span id="v-ph" class="val-badge" style="min-width:34px">34h</span>
          </div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Expanded hub size</div><div class="row-desc">Width and height when the Bento Hub is open</div></div>
          <div class="range-wrap">
            <input id="rng-hw" type="range" min="520" max="740" step="10" style="width:95px" oninput="val('v-hw',this.value+'w');setOpt('NotchHubWidth',+this.value)"><span id="v-hw" class="val-badge" style="min-width:38px">610w</span>
            <input id="rng-hh" type="range" min="240" max="360" step="10" style="width:75px" oninput="val('v-hh',this.value+'h');setOpt('NotchHubHeight',+this.value)"><span id="v-hh" class="val-badge" style="min-width:34px">290h</span>
          </div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Top edge margin</div><div class="row-desc">Gap between the top of your screen and the floating pill</div></div>
          <div class="range-wrap"><input id="rng-top" type="range" min="0" max="24" oninput="val('v-top',this.value+' px');setOpt('NotchTopMargin',+this.value)"><span id="v-top" class="val-badge">10 px</span></div>
        </div>
      </div>

      <div class="sec-label">Media &amp; Typography</div>
      <div class="group-card">
        <div class="row">
          <div class="row-info"><div class="row-title">Audio visualizer style</div><div class="row-desc">Reactive spectrum graphic shown during music playback</div></div>
          <div class="seg" id="seg-viz">
            <button data-val="bars" onclick="setOpt('VisualizerStyle','bars')">Bars</button>
            <button data-val="pixels" onclick="setOpt('VisualizerStyle','pixels')">Pixels</button>
            <button data-val="wave" onclick="setOpt('VisualizerStyle','wave')">Wave</button>
            <button data-val="off" onclick="setOpt('VisualizerStyle','off')">Off</button>
          </div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Progress bar style</div><div class="row-desc">Track scrubber style inside the media card</div></div>
          <div class="seg" id="seg-prog">
            <button data-val="wavy" onclick="setOpt('ProgressBarStyle','wavy')">Wavy</button>
            <button data-val="straight" onclick="setOpt('ProgressBarStyle','straight')">Straight</button>
            <button data-val="minimal" onclick="setOpt('ProgressBarStyle','minimal')">Minimal</button>
          </div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Interface scale</div><div class="row-desc">Density of labels and controls inside the hub</div></div>
          <div class="seg" id="seg-scale">
            <button data-val="compact" onclick="setOpt('UiScale','compact')">Compact</button>
            <button data-val="default" onclick="setOpt('UiScale','default')">Default</button>
            <button data-val="large" onclick="setOpt('UiScale','large')">Large</button>
          </div>
        </div>
      </div>
    </section>

    <!-- MOTION -->
    <section id="page-motion" class="page">
      <h1>Motion</h1>
      <div class="page-sub">Tune how the Dynamic Island expands, springs, and settles.</div>
      <div class="group-card">
        <div class="row">
          <div class="row-info"><div class="row-title">Animation curve</div><div class="row-desc">Spring physics feel when opening and closing the notch</div></div>
          <div class="seg" id="seg-motion">
            <button data-val="smooth" onclick="setOpt('MotionStyle','smooth')">Smooth</button>
            <button data-val="spring" onclick="setOpt('MotionStyle','spring')">Spring</button>
            <button data-val="bouncy" onclick="setOpt('MotionStyle','bouncy')">Bouncy</button>
            <button data-val="reduced" onclick="setOpt('MotionStyle','reduced')">Reduced</button>
          </div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Animation speed</div><div class="row-desc">Adjust overall transition speed multiplier</div></div>
          <div class="range-wrap"><input id="rng-spd" type="range" min="50" max="180" step="10" oninput="val('v-spd',this.value+'%');setOpt('AnimationSpeed',+this.value)"><span id="v-spd" class="val-badge">100%</span></div>
        </div>
        <div class="row" style="justify-content:center;padding:20px">
          <svg width="340" height="84" viewBox="0 0 340 84">
            <line x1="0" y1="74" x2="340" y2="74" stroke="rgba(255,255,255,0.12)" stroke-dasharray="4 4"/>
            <line x1="0" y1="22" x2="340" y2="22" stroke="rgba(255,255,255,0.12)" stroke-dasharray="4 4"/>
            <path id="spring-curve" d="M 10 74 C 60 74, 80 12, 130 16 C 175 20, 210 24, 330 22" fill="none" stroke="var(--accent)" stroke-width="3" stroke-linecap="round"/>
          </svg>
        </div>
      </div>
    </section>

    <!-- SHORTCUTS -->
    <section id="page-shortcuts" class="page">
      <h1>Shortcuts</h1>
      <div class="page-sub">Global keyboard shortcuts active whenever AetherNotch is running.</div>
      <div class="group-card">
        <div class="row"><div class="row-info"><div class="row-title">Pin / Unpin Bento Hub</div><div class="row-desc">Keep the island expanded over any window</div></div><span class="kbd">Ctrl + Alt + N</span></div>
        <div class="row"><div class="row-info"><div class="row-title">Universal Search &amp; Math Launcher</div><div class="row-desc">Instant calculator and app launcher</div></div><span class="kbd">Alt + Space</span></div>
        <div class="row"><div class="row-info"><div class="row-title">Zoom-Loupe Color Picker</div><div class="row-desc">Sample HEX / RGB / HSL from anywhere on screen</div></div><span class="kbd">Ctrl + Alt + P</span></div>
        <div class="row"><div class="row-info"><div class="row-title">Draw on Screen</div><div class="row-desc">Annotate over live windows with pen &amp; highlighter</div></div><span class="kbd">Ctrl + Alt + D</span></div>
        <div class="row"><div class="row-info"><div class="row-title">Offline Screen OCR</div><div class="row-desc">Extract text from any region using Windows OCR</div></div><span class="kbd">Ctrl + Alt + T</span></div>
        <div class="row"><div class="row-info"><div class="row-title">Switch Island Tabs</div><div class="row-desc">Hover expanded notch and scroll wheel (Shift+Scroll for volume)</div></div><span class="kbd">Mouse Wheel</span></div>
      </div>
    </section>

    <!-- WIDGETS -->
    <section id="page-widgets" class="page">
      <div style="display:flex;justify-content:space-between;align-items:center">
        <div>
          <h1>Widgets Studio</h1>
          <div class="page-sub">Drag any widget anywhere on your desktop • Hover a widget to move or remove it.</div>
        </div>
        <button class="btn-ghost" onclick="send({cmd:'openWidgetsFolder'})">Open Folder</button>
      </div>

      <div class="group-card" style="margin-bottom:16px">
        <div class="row">
          <div class="row-info"><div class="row-title">Lock widgets (Click-through mode)</div><div class="row-desc">Prevent accidental dragging once your desktop layout is perfect</div></div>
          <label class="switch"><input id="chk-wlock" type="checkbox" onchange="setOpt('WidgetsLocked',this.checked)"><span class="slider-pill"></span></label>
        </div>
      </div>

      <div class="grid-cards" id="widgets-grid"></div>
    </section>

    <!-- TASKBAR -->
    <section id="page-taskbar" class="page">
      <h1>Taskbar</h1>
      <div class="page-sub">Floating Windows app icons dock with auto-hide on hover and per-app scroll volume.</div>

      <div class="group-card">
        <div class="row">
          <div class="row-info"><div class="row-title">Enable custom taskbar</div><div class="row-desc">Show AetherNotch's floating glass taskbar</div></div>
          <label class="switch"><input id="chk-tb" type="checkbox" onchange="setOpt('EnableCustomTaskbar',this.checked)"><span class="slider-pill"></span></label>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Windows app icons only</div><div class="row-desc">Keep only running Windows app icons with zero extra clutter</div></div>
          <label class="switch"><input id="chk-tbi" type="checkbox" onchange="setOpt('TaskbarIconsOnly',this.checked)"><span class="slider-pill"></span></label>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Auto-hide &amp; show on hover</div><div class="row-desc">Hide the taskbar when not in use and smoothly reveal when you hover the edge</div></div>
          <label class="switch"><input id="chk-tba" type="checkbox" onchange="setOpt('TaskbarAutoHide',this.checked)"><span class="slider-pill"></span></label>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Hide native Windows taskbar</div><div class="row-desc">Automatically restored whenever you turn off or exit AetherNotch</div></div>
          <label class="switch"><input id="chk-tbn" type="checkbox" onchange="setOpt('HideNativeTaskbar',this.checked)"><span class="slider-pill"></span></label>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Layout style</div><div class="row-desc">3-Pill Islands, floating Dock, or edge-to-edge Full bar</div></div>
          <div class="seg" id="seg-tbstyle">
            <button data-val="islands" onclick="setOpt('TaskbarStyle','islands')">Islands</button>
            <button data-val="dock" onclick="setOpt('TaskbarStyle','dock')">Dock</button>
            <button data-val="full" onclick="setOpt('TaskbarStyle','full')">Full</button>
          </div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Screen edge</div><div class="row-desc">Anchor taskbar along bottom or top</div></div>
          <div class="seg" id="seg-tbedge">
            <button data-val="bottom" onclick="setOpt('TaskbarEdge','bottom')">Bottom</button>
            <button data-val="top" onclick="setOpt('TaskbarEdge','top')">Top</button>
          </div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Height</div></div>
          <div class="range-wrap"><input id="rng-tbh" type="range" min="36" max="68" oninput="val('v-tbh',this.value+' px');setOpt('TaskbarHeight',+this.value)"><span id="v-tbh" class="val-badge">48 px</span></div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Corner radius</div></div>
          <div class="range-wrap"><input id="rng-tbr" type="range" min="0" max="28" oninput="val('v-tbr',this.value+' px');setOpt('TaskbarCornerRadius',+this.value)"><span id="v-tbr" class="val-badge">16 px</span></div>
        </div>
        <div class="row">
          <div class="row-info"><div class="row-title">Opacity</div></div>
          <div class="range-wrap"><input id="rng-tbo" type="range" min="40" max="100" oninput="val('v-tbo',this.value+'%');setOpt('TaskbarOpacity',+this.value)"><span id="v-tbo" class="val-badge">94%</span></div>
        </div>
      </div>
    </section>

    <!-- PLUGINS -->
    <section id="page-plugins" class="page">
      <div style="display:flex;justify-content:space-between;align-items:center">
        <div>
          <h1>Plugin Store</h1>
          <div class="page-sub">Process-isolated JSON-over-stdio plugins with explicit permission checks.</div>
        </div>
        <div style="display:flex;gap:8px">
          <button class="btn-ghost" onclick="send({cmd:'refreshPlugins'})">Refresh</button>
          <button class="btn-ghost" onclick="send({cmd:'openPluginsFolder'})">Open Folder</button>
        </div>
      </div>
      <div class="grid-cards" id="plugins-grid" style="margin-top:12px"></div>
    </section>

    <!-- ABOUT -->
    <section id="page-about" class="page">
      <h1>About AetherNotch</h1>
      <div class="page-sub">100% free, local-first, zero-account, MIT open-source Windows desktop suite.</div>
      <img class="about-banner" src="data:image/jpeg;base64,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" alt="AetherNotch Cozy Cat" />
      <div class="group-card">
        <div class="row"><div class="row-info"><div class="row-title">Version</div><div class="row-desc">v3.1.0 • Built with .NET 9, WPF &amp; WebView2</div></div><span class="kbd">MIT License</span></div>
        <div class="row"><div class="row-info"><div class="row-title">Author</div><div class="row-desc">Devansh (@Devansh171021)</div></div><button class="btn-primary" onclick="send({cmd:'openGithub'})">View on GitHub</button></div>
        <div class="row"><div class="row-info"><div class="row-title">Privacy Guarantee</div><div class="row-desc">Zero accounts, zero telemetry, 100% offline-capable</div></div><span class="kbd">Local-First</span></div>
      </div>
    </section>
  </main>

<script>
const THEMES = [
  ['cozycat','Cozy Cat','#f27a2e'], ['obsidian','Obsidian','#38bdf8'], ['graphite','Graphite','#60a5fa'],
  ['slate','Slate','#38bdf8'], ['nord','Nord','#88c0d0'], ['evergreen','Evergreen','#34d399'],
  ['espresso','Espresso','#f59e0b'], ['plum','Plum','#c084fc'], ['rose','Rosé','#fb7185'],
  ['lavender','Lavender','#a78bfa'], ['sakura','Sakura','#ec4899'], ['porcelain','Porcelain','#2563eb']
];

const send = obj => window.chrome?.webview?.postMessage(JSON.stringify(obj));
const setOpt = (key, val) => send({ cmd: 'setOpt', key, val });
const val = (id, txt) => { const el = document.getElementById(id); if (el) el.textContent = txt; };

document.querySelectorAll('.nav-btn').forEach(btn => {
  btn.addEventListener('click', () => {
    document.querySelectorAll('.nav-btn').forEach(b => b.classList.remove('active'));
    document.querySelectorAll('.page').forEach(p => p.classList.remove('active'));
    btn.classList.add('active');
    document.getElementById('page-' + btn.dataset.page).classList.add('active');
  });
});

function setSeg(id, activeVal) {
  const el = document.getElementById(id);
  if (!el) return;
  el.querySelectorAll('button').forEach(b => b.classList.toggle('active', b.dataset.val === activeVal));
}

function updateLivePreview(c, accent) {
  const n = document.getElementById('live-notch');
  if (!n) return;
  n.style.width = Math.min(340, Math.max(170, c.NotchPillWidth)) + 'px';
  n.style.height = c.NotchPillHeight + 'px';
  const r = Math.min(c.NotchCornerRadius, Math.floor(c.NotchPillHeight / 2));
  n.style.borderRadius = c.CompactNotchShape === 'macos' || c.CompactNotchShape === 'trapezoid' ? `6px 6px ${r}px ${r}px` : `${r}px`;
  const op = c.ObsSafeGlass ? 0.99 : Math.max(0.4, c.GlassOpacity / 100);
  n.style.background = `rgba(18,19,25,${op.toFixed(2)})`;
  n.style.borderColor = c.ShowBorderGlow ? accent : 'rgba(255,255,255,0.12)';
  const viz = document.getElementById('live-viz');
  if (viz) viz.style.display = c.VisualizerStyle === 'off' ? 'none' : 'inline-flex';
}

window.hydrateState = state => {
  const c = state.config;
  const acc = state.accentHex || '#f27a2e';
  document.documentElement.style.setProperty('--accent', acc);
  document.documentElement.style.setProperty('--accent-soft', acc + '26');
  document.getElementById('clr-accent').value = acc;

  // General
  document.getElementById('chk-island').checked = c.EnableDynamicIsland;
  document.getElementById('chk-hover').checked = c.HoverToOpen;
  document.getElementById('rng-hdelay').value = c.HoverOpenDelayMs; val('v-hdelay', c.HoverOpenDelayMs + ' ms');
  document.getElementById('chk-autoclose').checked = c.AutoCloseOnLeave;
  document.getElementById('rng-cdelay').value = c.CloseDelayMs; val('v-cdelay', c.CloseDelayMs + ' ms');
  document.getElementById('chk-scroll').checked = c.ScrollSwitchesTabs;
  document.getElementById('chk-max').checked = c.ShrinkOnMaximized;
  document.getElementById('chk-desk').checked = c.ExpandOnDesktop;
  document.getElementById('chk-fs').checked = c.HideOnFullscreen;
  setSeg('seg-mon', c.TargetMonitor);
  document.getElementById('chk-hud').checked = c.ShowSystemHud;
  document.getElementById('chk-priv').checked = c.ShowPrivacyDots;
  document.getElementById('chk-launch').checked = c.EnableLauncher;
  document.getElementById('chk-start').checked = c.LaunchAtStartup;

  // Appearance
  setSeg('seg-shape', c.CompactNotchShape);
  document.getElementById('chk-glow').checked = c.ShowBorderGlow;
  document.getElementById('chk-obs').checked = c.ObsSafeGlass;
  document.getElementById('rng-opac').value = c.GlassOpacity; val('v-opac', c.GlassOpacity + '%');
  document.getElementById('rng-rad').value = c.NotchCornerRadius; val('v-rad', c.NotchCornerRadius + ' px');
  document.getElementById('rng-pw').value = c.NotchPillWidth; val('v-pw', c.NotchPillWidth + 'w');
  document.getElementById('rng-ph').value = c.NotchPillHeight; val('v-ph', c.NotchPillHeight + 'h');
  document.getElementById('rng-hw').value = c.NotchHubWidth; val('v-hw', c.NotchHubWidth + 'w');
  document.getElementById('rng-hh').value = c.NotchHubHeight; val('v-hh', c.NotchHubHeight + 'h');
  document.getElementById('rng-top').value = c.NotchTopMargin; val('v-top', c.NotchTopMargin + ' px');
  setSeg('seg-viz', c.VisualizerStyle);
  setSeg('seg-prog', c.ProgressBarStyle);
  setSeg('seg-scale', c.UiScale);
  updateLivePreview(c, acc);

  // Motion
  setSeg('seg-motion', c.MotionStyle);
  document.getElementById('rng-spd').value = c.AnimationSpeed; val('v-spd', c.AnimationSpeed + '%');
  const curves = {
    smooth: 'M 10 74 C 90 74, 140 22, 330 22',
    spring: 'M 10 74 C 60 74, 80 12, 130 16 C 175 20, 210 24, 330 22',
    bouncy: 'M 10 74 C 45 74, 65 4, 110 12 C 150 28, 190 14, 240 24 C 280 20, 305 22, 330 22',
    reduced: 'M 10 74 L 18 22 L 330 22'
  };
  document.getElementById('spring-curve').setAttribute('d', curves[c.MotionStyle] || curves.spring);

  // Taskbar
  document.getElementById('chk-tb').checked = c.EnableCustomTaskbar;
  document.getElementById('chk-tbi').checked = c.TaskbarIconsOnly;
  document.getElementById('chk-tba').checked = c.TaskbarAutoHide;
  document.getElementById('chk-tbn').checked = c.HideNativeTaskbar;
  setSeg('seg-tbstyle', c.TaskbarStyle);
  setSeg('seg-tbedge', c.TaskbarEdge);
  document.getElementById('rng-tbh').value = c.TaskbarHeight; val('v-tbh', Math.round(c.TaskbarHeight) + ' px');
  document.getElementById('rng-tbr').value = c.TaskbarCornerRadius; val('v-tbr', Math.round(c.TaskbarCornerRadius) + ' px');
  document.getElementById('rng-tbo').value = c.TaskbarOpacity; val('v-tbo', Math.round(c.TaskbarOpacity) + '%');

  // Widgets
  document.getElementById('chk-wlock').checked = c.WidgetsLocked;
  const sr = document.getElementById('swatch-row');
  sr.innerHTML = THEMES.map(([k,n,col]) =>
    `<button class="swatch ${c.ThemePreset===k && !c.UseWallpaperAccent && !c.CustomAccentHex ? 'active':''}" onclick="send({cmd:'setTheme',key:'${k}'})"><span class="dot" style="background:${col}"></span>${n}</button>`
  ).join('');

  const wg = document.getElementById('widgets-grid');
  wg.innerHTML = state.widgets.map(w => `
    <div class="item-card ${w.active ? 'active' : ''}">
      <div><div class="item-cat">${w.category}</div><div class="item-name">${w.name}</div><div class="item-desc">${w.description}</div></div>
      <button class="${w.active ? 'btn-primary' : 'btn-ghost'}" onclick="send({cmd:'toggleWidget',id:'${w.id}'})">${w.active ? 'Active on Desktop ✓' : '+ Add to Desktop'}</button>
    </div>`).join('');

  const pg = document.getElementById('plugins-grid');
  pg.innerHTML = state.plugins.length === 0
    ? `<div style="color:var(--muted);font-size:12.5px">No remote plugins loaded yet. Click Refresh or drop a plugin folder inside Plugins Folder.</div>`
    : state.plugins.map(p => `
      <div class="item-card ${p.installed ? 'active' : ''}">
        <div><div class="item-cat">${p.category} • v${p.version}</div><div class="item-name">${p.name}</div><div class="item-desc">by ${p.author} • perms: ${p.perms}</div></div>
        <button class="${p.installed ? 'btn-primary' : 'btn-ghost'}" onclick="send({cmd:'installPlugin',id:'${p.id}'})">${p.installed ? 'Installed ✓' : '1-Click Install'}</button>
      </div>`).join('');
};

window.addEventListener('DOMContentLoaded', () => send({ cmd: 'ready' }));
</script>
</body>
</html>
""";
}
