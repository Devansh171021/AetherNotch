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
    --bg: #09090b;
    --sidebar: #0e0e11;
    --card: #121216;
    --card-hi: #18181e;
    --border: rgba(255,255,255,0.08);
    --text: #f4f4f6;
    --muted: #848896;
    --accent: #f27a2e;
  }
  * { box-sizing: border-box; margin: 0; padding: 0; user-select: none; font-family: 'Segoe UI Variable', 'Segoe UI', system-ui, sans-serif; }
  html, body { width: 100%; height: 100%; background: var(--bg); color: var(--text); overflow: hidden; display: flex; flex-direction: column; }

  .titlebar { height: 36px; display: flex; align-items: center; justify-content: flex-end; background: var(--bg); border-bottom: 1px solid rgba(255,255,255,0.05); padding: 0 8px; flex-shrink: 0; }
  .drag-zone { flex: 1; height: 100%; cursor: grab; display: flex; align-items: center; padding-left: 14px; font-size: 11px; color: #525563; letter-spacing: 0.3px; }
  .win-btn { width: 34px; height: 26px; border: none; background: transparent; color: var(--muted); border-radius: 6px; cursor: pointer; font-size: 12px; display: inline-flex; align-items: center; justify-content: center; }
  .win-btn:hover { background: rgba(255,255,255,0.08); color: #fff; }
  .win-btn.close:hover { background: #dc2626; color: #fff; }

  .layout { flex: 1; display: flex; min-height: 0; }
  aside { width: 236px; background: var(--sidebar); border-right: 1px solid var(--border); display: flex; flex-direction: column; padding: 14px 12px; flex-shrink: 0; }
  .brand { display: flex; align-items: center; gap: 10px; padding: 2px 6px 14px; }
  .brand img { width: 32px; height: 32px; border-radius: 9px; object-fit: cover; }
  .brand-title { font-size: 14.5px; font-weight: 700; letter-spacing: -0.2px; }
  .brand-sub { font-size: 10.5px; color: var(--muted); }

  .search-box { display: flex; align-items: center; gap: 7px; background: rgba(255,255,255,0.045); border: 1px solid var(--border); border-radius: 9px; padding: 6px 9px; margin-bottom: 14px; }
  .search-box input { border: none; background: transparent; color: var(--text); font-size: 11.5px; width: 100%; outline: none; user-select: text; }
  .search-box span { font-size: 10px; color: var(--muted); border: 1px solid var(--border); padding: 1px 5px; border-radius: 5px; }

  .nav-btn { display: flex; align-items: center; gap: 10px; width: 100%; border: none; background: transparent; color: #9ca0ae; padding: 8px 10px; border-radius: 9px; font-size: 12.5px; font-weight: 500; cursor: pointer; text-align: left; transition: all 0.14s; margin-bottom: 2px; }
  .nav-btn:hover { background: rgba(255,255,255,0.05); color: #fff; }
  .nav-btn.active { background: rgba(255,255,255,0.1); color: #fff; font-weight: 600; }
  .nav-btn svg { width: 15px; height: 15px; stroke: currentColor; fill: none; stroke-width: 1.85; stroke-linecap: round; stroke-linejoin: round; }

  .side-foot { margin-top: auto; padding-top: 12px; border-top: 1px solid var(--border); display: flex; flex-direction: column; gap: 6px; }
  .quit-btn { width: 100%; border: 1px solid var(--border); background: rgba(255,255,255,0.04); color: #d4d4d8; padding: 7px 10px; border-radius: 9px; font-size: 11.5px; font-weight: 600; cursor: pointer; }
  .quit-btn:hover { background: rgba(239,68,68,0.16); border-color: rgba(239,68,68,0.45); color: #fff; }

  main { flex: 1; overflow-y: auto; padding: 24px 36px 52px; }
  main::-webkit-scrollbar { width: 6px; }
  main::-webkit-scrollbar-thumb { background: rgba(255,255,255,0.12); border-radius: 99px; }

  .page { display: none; max-width: 740px; }
  .page.active { display: block; animation: fadeIn 0.15s ease; }
  @keyframes fadeIn { from { opacity: 0; transform: translateY(4px); } to { opacity: 1; transform: translateY(0); } }

  h1 { font-size: 21px; font-weight: 700; letter-spacing: -0.3px; }
  .page-sub { font-size: 12px; color: var(--muted); margin: 3px 0 20px; }
  .sec-lbl { font-size: 10.5px; font-weight: 700; color: #666a78; letter-spacing: 0.7px; text-transform: uppercase; margin: 22px 0 10px 2px; }

  .group { background: var(--card); border: 1px solid var(--border); border-radius: 13px; overflow: hidden; }
  .row { display: flex; align-items: center; justify-content: space-between; gap: 16px; padding: 12px 15px; border-bottom: 1px solid var(--border); }
  .row:last-child { border-bottom: none; }
  .row-t { font-size: 12.5px; font-weight: 600; }
  .row-d { font-size: 11px; color: var(--muted); margin-top: 2px; }

  .sw { position: relative; width: 38px; height: 21px; flex-shrink: 0; cursor: pointer; }
  .sw input { opacity: 0; width: 0; height: 0; }
  .sw span { position: absolute; inset: 0; border-radius: 99px; background: rgba(255,255,255,0.14); transition: background 0.18s; }
  .sw span::before { content: ""; position: absolute; width: 15px; height: 15px; left: 3px; top: 3px; border-radius: 50%; background: #fff; transition: transform 0.2s cubic-bezier(0.22,1.2,0.36,1); }
  .sw input:checked + span { background: #ffffff; }
  .sw input:checked + span::before { transform: translateX(17px); background: #09090b; }

  .seg { display: inline-flex; background: rgba(255,255,255,0.05); border: 1px solid var(--border); border-radius: 8px; padding: 2px; gap: 2px; flex-shrink: 0; }
  .seg button { border: none; background: transparent; color: var(--muted); font-size: 11px; font-weight: 600; padding: 5px 10px; border-radius: 6px; cursor: pointer; transition: all 0.14s; }
  .seg button.active { background: #ffffff; color: #09090b; }

  select { background: #1a1a20; color: #fff; border: 1px solid var(--border); border-radius: 8px; padding: 5px 10px; font-size: 11.5px; font-weight: 600; outline: none; cursor: pointer; }
  .rng { display: flex; align-items: center; gap: 10px; }
  input[type=range] { accent-color: #ffffff; width: 145px; cursor: pointer; }
  .badge { font-size: 11px; font-weight: 600; color: var(--muted); min-width: 44px; text-align: right; }

  .card-grid-2 { display: grid; grid-template-columns: 1fr 1fr; gap: 10px; }
  .card-grid-3 { display: grid; grid-template-columns: 1fr 1fr 1fr; gap: 10px; }
  .vcard { background: var(--card); border: 1.5px solid var(--border); border-radius: 13px; padding: 12px; cursor: pointer; text-align: left; color: var(--text); transition: all 0.15s; display: flex; flex-direction: column; gap: 8px; }
  .vcard:hover { background: var(--card-hi); border-color: rgba(255,255,255,0.18); }
  .vcard.active { border-color: #ffffff; background: #16161c; }
  .v-mock { height: 62px; border-radius: 9px; background: #0a0a0d; border: 1px solid rgba(255,255,255,0.06); position: relative; display: flex; justify-content: center; overflow: hidden; }
  .v-title { font-size: 12.5px; font-weight: 700; }
  .v-desc { font-size: 11px; color: var(--muted); line-height: 1.35; }

  .stage { height: 132px; border-radius: 14px; background: #050507; border: 1px solid var(--border); position: relative; display: flex; justify-content: center; align-items: flex-start; overflow: hidden; }
  .stage-toggle { position: absolute; right: 12px; top: 12px; z-index: 4; }
  .pv-pill { background: #0d0d11; border: 1px solid rgba(255,255,255,0.15); color: #fff; transition: all 0.24s cubic-bezier(0.22,1.15,0.36,1); display: flex; align-items: center; justify-content: space-between; padding: 0 14px; font-size: 11px; font-weight: 600; }

  .dots { display: flex; gap: 8px; flex-wrap: wrap; align-items: center; }
  .cdot { width: 18px; height: 18px; border-radius: 50%; border: 2px solid transparent; cursor: pointer; transition: transform 0.12s; }
  .cdot:hover { transform: scale(1.15); }
  .cdot.active { border-color: #fff; box-shadow: 0 0 0 2px rgba(255,255,255,0.2); }

  .grid-cards { display: grid; grid-template-columns: repeat(auto-fill, minmax(210px, 1fr)); gap: 10px; }
  .icard { background: var(--card); border: 1px solid var(--border); border-radius: 13px; padding: 13px; display: flex; flex-direction: column; justify-content: space-between; gap: 10px; }
  .icard.active { border-color: #ffffff; }
  .btn-w { border: none; background: #fff; color: #09090b; font-weight: 700; font-size: 11px; padding: 6px 12px; border-radius: 8px; cursor: pointer; }
  .btn-g { border: 1px solid var(--border); background: rgba(255,255,255,0.05); color: #e4e4e7; font-weight: 600; font-size: 11px; padding: 6px 12px; border-radius: 8px; cursor: pointer; }
  .btn-g:hover { background: rgba(255,255,255,0.11); }
  .banner-img { width: 100%; max-width: 360px; border-radius: 13px; border: 1px solid var(--border); margin-bottom: 14px; }
</style>
</head>
<body>
  <div class="titlebar">
    <div class="drag-zone" onmousedown="send({cmd:'winDrag'})">AetherNotch • v4.0.0</div>
    <button class="win-btn" onclick="send({cmd:'winMin'})">—</button>
    <button class="win-btn" onclick="send({cmd:'winMax'})">□</button>
    <button class="win-btn close" onclick="send({cmd:'winClose'})">✕</button>
  </div>

  <div class="layout">
    <aside>
      <div class="brand">
        <img src="data:image/png;base64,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" alt="AetherNotch" />
        <div>
          <div class="brand-title">AetherNotch</div>
          <div class="brand-sub">Cozy Obsidian Suite</div>
        </div>
      </div>

      <div class="search-box">
        <input id="q-search" type="text" placeholder="Search settings..." oninput="filterSettings(this.value)" />
        <span>Ctrl+K</span>
      </div>

      <button class="nav-btn active" data-p="general"><svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="3"/><path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 0 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 0 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 0 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 0 1 0-4h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 0 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 0 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 0 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9c.26.6.85 1 1.51 1H21a2 2 0 0 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1z"/></svg>General</button>
      <button class="nav-btn" data-p="notch"><svg viewBox="0 0 24 24"><rect x="3" y="4" width="18" height="16" rx="3"/><path d="M9 4v3a1 1 0 0 0 1 1h4a1 1 0 0 0 1-1V4"/></svg>Notch</button>
      <button class="nav-btn" data-p="appearance"><svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="9"/><path d="M12 3v18"/></svg>Appearance</button>
      <button class="nav-btn" data-p="modules"><svg viewBox="0 0 24 24"><rect x="3" y="3" width="7" height="7" rx="1.5"/><rect x="14" y="3" width="7" height="7" rx="1.5"/><rect x="3" y="14" width="7" height="7" rx="1.5"/><rect x="14" y="14" width="7" height="7" rx="1.5"/></svg>Modules</button>
      <button class="nav-btn" data-p="taskbar"><svg viewBox="0 0 24 24"><rect x="2" y="15" width="20" height="6" rx="2"/><path d="M6 18h2M11 18h2M16 18h2"/></svg>Taskbar Dock</button>
      <button class="nav-btn" data-p="widgets"><svg viewBox="0 0 24 24"><rect x="3" y="4" width="8" height="8" rx="2"/><rect x="13" y="4" width="8" height="5" rx="2"/><rect x="13" y="11" width="8" height="9" rx="2"/><rect x="3" y="14" width="8" height="6" rx="2"/></svg>Widgets</button>
      <button class="nav-btn" data-p="plugins"><svg viewBox="0 0 24 24"><path d="M12 2v4M12 18v4M4.93 4.93l2.83 2.83M16.24 16.24l2.83 2.83M2 12h4M18 12h4"/></svg>Plugins</button>
      <button class="nav-btn" data-p="about"><svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="10"/><path d="M12 16v-4M12 8h.01"/></svg>About</button>

      <div class="side-foot">
        <div style="font-size:10.5px;color:#5a5e6d;text-align:center">Free • Local-First • MIT</div>
        <button class="quit-btn" onclick="send({cmd:'quit'})">Quit AetherNotch</button>
      </div>
    </aside>

    <main>
      <section id="p-general" class="page active">
        <h1>General</h1>
        <div class="page-sub">Startup, shortcuts, timing, and units.</div>
        <div class="group">
          <div class="row"><div><div class="row-t">Start AetherNotch when Windows starts</div><div class="row-d">Launch automatically when you sign in to Windows</div></div><label class="sw"><input id="c-start" type="checkbox" onchange="opt('LaunchAtStartup',this.checked)"><span></span></label></div>
          <div class="row"><div><div class="row-t">Universal Launcher (Alt+Space)</div><div class="row-d">Instant app search and math evaluator anywhere</div></div><label class="sw"><input id="c-launch" type="checkbox" onchange="opt('EnableLauncher',this.checked)"><span></span></label></div>
          <div class="row"><div><div class="row-t">Time format</div><div class="row-d">Used by the notch, home, and widgets</div></div><div class="seg" id="seg-tf"><button data-v="system" onclick="opt('TimeFormat','system')">System</button><button data-v="12h" onclick="opt('TimeFormat','12h')">12-hour</button><button data-v="24h" onclick="opt('TimeFormat','24h')">24-hour</button></div></div>
          <div class="row"><div><div class="row-t">Temperature</div><div class="row-d">Used in Home and Weather modules</div></div><div class="seg" id="seg-tu"><button data-v="c" onclick="opt('TempUnit','c')">°C</button><button data-v="f" onclick="opt('TempUnit','f')">°F</button></div></div>
          <div class="row"><div><div class="row-t">Hover open delay</div><div class="row-d">Prevent accidental triggers when passing near the top edge</div></div><div class="rng"><input id="r-hd" type="range" min="0" max="400" step="20" oninput="txt('v-hd',this.value+' ms');opt('HoverOpenDelayMs',+this.value)"><span id="v-hd" class="badge">90 ms</span></div></div>
          <div class="row"><div><div class="row-t">Close delay</div><div class="row-d">Grace period before collapsing after cursor leaves</div></div><div class="rng"><input id="r-cd" type="range" min="40" max="900" step="20" oninput="txt('v-cd',this.value+' ms');opt('CloseDelayMs',+this.value)"><span id="v-cd" class="badge">240 ms</span></div></div>
        </div>
      </section>

      <section id="p-notch" class="page">
        <h1>Notch</h1>
        <div class="page-sub">Shape, behavior, cat eyes, edge light, and live preview.</div>

        <div class="stage">
          <div class="seg stage-toggle" id="seg-pv">
            <button class="active" onclick="pvMode='resting';renderPreview()">Resting</button>
            <button onclick="pvMode='open';renderPreview()">Open</button>
          </div>
          <div id="pv-pill" class="pv-pill" style="width:210px;height:28px;border-radius:0 0 14px 14px">
            <span>12:45 PM</span><span style="color:#22c55e">100%</span>
          </div>
        </div>

        <div class="sec-lbl">Visibility</div>
        <div class="card-grid-2" id="grid-vis">
          <button class="vcard" data-v="always" onclick="opt('VisibilityMode','always')"><div class="v-mock"><div style="width:74px;height:14px;background:#262630;border-radius:0 0 8px 8px"></div></div><div class="v-title">Always</div><div class="v-desc">Always visible on screen. Fullscreen rules still apply.</div></button>
          <button class="vcard" data-v="smart" onclick="opt('VisibilityMode','smart')"><div class="v-mock"><div style="width:74px;height:14px;background:#262630;border-radius:0 0 8px 8px"></div></div><div class="v-title">Smart</div><div class="v-desc">Full on the desktop, tucked away over maximized apps.</div></button>
          <button class="vcard" data-v="minimal" onclick="opt('VisibilityMode','minimal')"><div class="v-mock"><div style="width:32px;height:7px;background:#262630;border-radius:0 0 5px 5px"></div></div><div class="v-title">Minimal</div><div class="v-desc">Just a small arrow at the top. Hover to peek or open.</div></button>
          <button class="vcard" data-v="hidden" onclick="opt('VisibilityMode','hidden')"><div class="v-mock"></div><div class="v-title">Hidden</div><div class="v-desc">Nothing on screen. Open via Ctrl+Alt+N or System Tray.</div></button>
        </div>

        <div class="sec-lbl">Over Maximized Apps</div>
        <div class="card-grid-2" id="grid-max">
          <button class="vcard" data-v="arrow" onclick="opt('MaximizedBehavior','arrow')"><div class="v-mock"><div style="width:28px;height:8px;background:#262630;border-radius:0 0 5px 5px"></div></div><div class="v-title">Arrow only</div><div class="v-desc">Tiny arrow at the top edge so it never covers browser tabs.</div></button>
          <button class="vcard" data-v="mini" onclick="opt('MaximizedBehavior','mini')"><div class="v-mock"><div style="width:62px;height:12px;background:#262630;border-radius:0 0 7px 7px"></div></div><div class="v-title">Mini notch</div><div class="v-desc">Compact notch pill instead of the arrow.</div></button>
        </div>

        <div class="sec-lbl">Style</div>
        <div class="card-grid-3" id="grid-style">
          <button class="vcard" data-v="line" onclick="opt('NotchStyle','line')"><div class="v-mock"><div style="width:92px;height:5px;background:#3a3a46;border-radius:0 0 4px 4px"></div></div><div class="v-title">Line</div><div class="v-desc">Slim bar along top edge.</div></button>
          <button class="vcard" data-v="notch" onclick="opt('NotchStyle','notch')"><div class="v-mock"><div style="width:76px;height:16px;background:#262630;border-radius:0 0 9px 9px"></div></div><div class="v-title">Notch</div><div class="v-desc">Grows out of the top edge.</div></button>
          <button class="vcard" data-v="island" onclick="opt('NotchStyle','island')"><div class="v-mock" style="padding-top:8px"><div style="width:76px;height:16px;background:#262630;border-radius:99px"></div></div><div class="v-title">Island</div><div class="v-desc">Floating pill below edge.</div></button>
        </div>

        <div class="group" style="margin-top:12px">
          <div class="row"><div><div class="row-t">Notch shape</div><div class="row-d">Fine-tune the resting silhouette</div></div><select id="sel-shape" onchange="opt('NotchShape',this.value)"><option value="default">Default</option><option value="compact">Compact</option><option value="wide">Wide</option><option value="circular">Circular</option><option value="minimal">Minimal</option><option value="dynamic">Dynamic</option></select></div>
          <div class="row"><div><div class="row-t">Size</div><div class="row-d">Scales the resting notch</div></div><div class="rng"><input id="r-sz" type="range" min="75" max="130" step="5" oninput="txt('v-sz',this.value+'%');opt('NotchSizePercent',+this.value)"><span id="v-sz" class="badge">100%</span></div></div>
          <div class="row"><div><div class="row-t">Opens on</div><div class="row-d">Hover to open at once, or click to expand</div></div><div class="seg" id="seg-open"><button data-v="hover" onclick="opt('OpensOn','hover')">Hover</button><button data-v="click" onclick="opt('OpensOn','click')">Click</button></div></div>
          <div class="row"><div><div class="row-t">Show notch</div><div class="row-d">Toggle the Dynamic Island without quitting</div></div><label class="sw"><input id="c-island" type="checkbox" onchange="opt('EnableDynamicIsland',this.checked)"><span></span></label></div>
        </div>

        <div class="sec-lbl">Behavior</div>
        <div class="group">
          <div class="row"><div><div class="row-t">Hide in fullscreen</div><div class="row-d">Apps, videos, and games stay completely unobstructed</div></div><label class="sw"><input id="c-fs" type="checkbox" onchange="opt('HideOnFullscreen',this.checked)"><span></span></label></div>
          <div class="row"><div><div class="row-t">Show events over apps</div><div class="row-d">Briefly surface clipboard, USB, and lock-key banners</div></div><label class="sw"><input id="c-ev" type="checkbox" onchange="opt('ShowEventsOverApps',this.checked)"><span></span></label></div>
          <div class="row"><div><div class="row-t">Scroll wheel switches tabs</div><div class="row-d">Scroll inside the open notch to cycle dock modules</div></div><label class="sw"><input id="c-scr" type="checkbox" onchange="opt('ScrollSwitchesTabs',this.checked)"><span></span></label></div>
        </div>

        <div class="sec-lbl">Cozy Cat Pet &amp; Eyes</div>
        <div class="group" style="margin-bottom:10px">
          <div class="row"><div><div class="row-t">Cozy Cat companion</div><div class="row-d">Show a tiny cat badge in your resting notch</div></div><label class="sw"><input id="c-pet" type="checkbox" onchange="opt('EnableCatPet',this.checked)"><span></span></label></div>
          <div class="row"><div><div class="row-t">Animated cursor-tracking eyes</div><div class="row-d">Two expressive eyes that follow your cursor and squint on hover</div></div><label class="sw"><input id="c-eyes" type="checkbox" onchange="opt('EnableEyes',this.checked)"><span></span></label></div>
        </div>
        <div class="card-grid-2" id="grid-eyes">
          <button class="vcard" data-v="amber" onclick="opt('EyesStyle','amber')"><div class="v-title">Amber Cat</div><div class="v-desc">Warm Cozy Cat amber slit pupils that react when you near.</div></button>
          <button class="vcard" data-v="classic" onclick="opt('EyesStyle','classic')"><div class="v-title">Classic</div><div class="v-desc">Clean crisp white eyes that follow your cursor.</div></button>
          <button class="vcard" data-v="bubble" onclick="opt('EyesStyle','bubble')"><div class="v-title">Bubble</div><div class="v-desc">Big glossy expressive toy eyes.</div></button>
          <button class="vcard" data-v="jade" onclick="opt('EyesStyle','jade')"><div class="v-title">Jade</div><div class="v-desc">Emerald cat eyes with slit pupils.</div></button>
        </div>

        <div class="sec-lbl">When Closed, Show</div>
        <div class="group">
          <div class="row"><div><div class="row-t">Time</div></div><label class="sw"><input id="c-ct" type="checkbox" onchange="opt('ShowClosedTime',this.checked)"><span></span></label></div>
          <div class="row"><div><div class="row-t">Date</div></div><label class="sw"><input id="c-cd" type="checkbox" onchange="opt('ShowClosedDate',this.checked)"><span></span></label></div>
          <div class="row"><div><div class="row-t">Battery</div></div><label class="sw"><input id="c-cb" type="checkbox" onchange="opt('ShowClosedBattery',this.checked)"><span></span></label></div>
          <div class="row"><div><div class="row-t">Now Playing</div></div><label class="sw"><input id="c-cm" type="checkbox" onchange="opt('ShowClosedNowPlaying',this.checked)"><span></span></label></div>
          <div class="row"><div><div class="row-t">Mic &amp; Camera privacy dots</div></div><label class="sw"><input id="c-cp" type="checkbox" onchange="opt('ShowClosedPrivacy',this.checked)"><span></span></label></div>
        </div>

        <div class="sec-lbl">Edge Light</div>
        <div class="group" style="margin-bottom:10px">
          <div class="row"><div><div class="row-t">Edge light</div><div class="row-d">Animated light that runs along the notch outline</div></div><label class="sw"><input id="c-edge" type="checkbox" onchange="opt('EdgeLightEnabled',this.checked)"><span></span></label></div>
        </div>
        <div class="card-grid-3" id="grid-edge">
          <button class="vcard" data-v="comet" onclick="opt('EdgeLightStyle','comet')"><div class="v-title">Comet</div><div class="v-desc">One light travels along the rim.</div></button>
          <button class="vcard" data-v="twin" onclick="opt('EdgeLightStyle','twin')"><div class="v-title">Twin comets</div><div class="v-desc">Two opposing lights meet &amp; sweep.</div></button>
          <button class="vcard" data-v="breathe" onclick="opt('EdgeLightStyle','breathe')"><div class="v-title">Breathe</div><div class="v-desc">Entire outline pulses softly.</div></button>
        </div>
        <div class="group" style="margin-top:10px">
          <div class="row"><div><div class="row-t">Color</div></div><div class="dots" id="edge-dots"></div></div>
          <div class="row"><div><div class="row-t">Intensity</div></div><div class="rng"><input id="r-ei" type="range" min="20" max="100" oninput="txt('v-ei',this.value+'%');opt('EdgeLightIntensity',+this.value)"><span id="v-ei" class="badge">80%</span></div></div>
          <div class="row"><div><div class="row-t">Speed</div></div><div class="seg" id="seg-es"><button data-v="slow" onclick="opt('EdgeLightSpeed','slow')">Slow</button><button data-v="normal" onclick="opt('EdgeLightSpeed','normal')">Normal</button><button data-v="fast" onclick="opt('EdgeLightSpeed','fast')">Fast</button></div></div>
          <div class="row"><div><div class="row-t">When</div></div><div class="seg" id="seg-ew"><button data-v="always" onclick="opt('EdgeLightWhen','always')">Always</button><button data-v="events" onclick="opt('EdgeLightWhen','events')">On events &amp; hover</button></div></div>
        </div>
      </section>

      <section id="p-appearance" class="page">
        <h1>Appearance</h1>
        <div class="page-sub">Theme, surface opacity, hairline outline, and shadow depth.</div>

        <div class="sec-lbl">Theme</div>
        <div class="card-grid-2" id="grid-theme">
          <button class="vcard" data-v="pureblack" onclick="opt('ThemePreset','pureblack')"><div class="v-mock" style="background:#050506"><div style="width:90px;height:20px;background:#0a0a0c;border:1px solid rgba(255,255,255,0.2);border-radius:0 0 10px 10px"></div></div><div class="v-title">Pure Black</div><div class="v-desc">Monochrome on true OLED black.</div></button>
          <button class="vcard" data-v="ember" onclick="opt('ThemePreset','ember')"><div class="v-mock" style="background:#0b0807"><div style="width:90px;height:20px;background:#120d0a;border:1px solid #f27a2e;border-radius:0 0 10px 10px"></div></div><div class="v-title">Ember Dark (Cozy Cat)</div><div class="v-desc">Obsidian black with warm amber accent matching your logo.</div></button>
          <button class="vcard" data-v="vivid" onclick="opt('ThemePreset','vivid')"><div class="v-mock" style="background:#070a10"><div style="width:90px;height:20px;background:#0c1322;border:1px solid #38bdf8;border-radius:0 0 10px 10px"></div></div><div class="v-title">Vivid</div><div class="v-desc">Deep black with electric cyan-blue accent.</div></button>
          <button class="vcard" data-v="silver" onclick="opt('ThemePreset','silver')"><div class="v-mock" style="background:#d4d4d8"><div style="width:90px;height:20px;background:#f4f4f6;border:1px solid rgba(0,0,0,0.2);border-radius:0 0 10px 10px"></div></div><div class="v-title">Silver</div><div class="v-desc">Crisp light glass surface with dark typography.</div></button>
        </div>

        <div class="sec-lbl">Surface</div>
        <div class="group">
          <div class="row"><div><div class="row-t">Closed notch opacity</div><div class="row-d">Background translucency</div></div><div class="rng"><input id="r-op" type="range" min="50" max="100" oninput="txt('v-op',this.value+'%');opt('ClosedOpacity',+this.value)"><span id="v-op" class="badge">96%</span></div></div>
          <div class="row"><div><div class="row-t">Outline</div><div class="row-d">Crisp hairline rim around the notch</div></div><label class="sw"><input id="c-out" type="checkbox" onchange="opt('OutlineEnabled',this.checked)"><span></span></label></div>
          <div class="row"><div><div class="row-t">Outline width</div></div><div class="seg" id="seg-ow"><button data-v="1" onclick="opt('OutlineWidth',1)">1 px</button><button data-v="2" onclick="opt('OutlineWidth',2)">2 px</button><button data-v="3" onclick="opt('OutlineWidth',3)">3 px</button></div></div>
          <div class="row"><div><div class="row-t">Tint accent from wallpaper</div><div class="row-d">Automatically sample your desktop wallpaper's dominant color</div></div><label class="sw"><input id="c-wp" type="checkbox" onchange="opt('TintOutlineFromWallpaper',this.checked)"><span></span></label></div>
          <div class="row"><div><div class="row-t">Shadow</div><div class="row-d">Depth under the open notch</div></div><div class="seg" id="seg-sh"><button data-v="none" onclick="opt('ShadowDepth','none')">None</button><button data-v="subtle" onclick="opt('ShadowDepth','subtle')">Subtle</button><button data-v="medium" onclick="opt('ShadowDepth','medium')">Medium</button><button data-v="deep" onclick="opt('ShadowDepth','deep')">Deep</button></div></div>
        </div>
      </section>

      <section id="p-modules" class="page">
        <h1>Modules</h1>
        <div class="page-sub">Choose what lives in your island's bottom icon dock. Everything opens inside the island.</div>
        <div class="group" id="mod-list"></div>
      </section>

      <section id="p-taskbar" class="page">
        <h1>Taskbar Dock</h1>
        <div class="page-sub">Obsidian glass floating dock — Windows app icons only, right-click to pin, scroll for app volume.</div>

        <div class="group" style="margin-bottom:14px">
          <div class="row"><div><div class="row-t">Enable Obsidian Dock</div><div class="row-d">Show the floating icons-only dock along your screen edge</div></div><label class="sw"><input id="c-tb" type="checkbox" onchange="opt('EnableCustomTaskbar',this.checked)"><span></span></label></div>
          <div class="row"><div><div class="row-t">Hide native Windows taskbar</div><div class="row-d">Automatically restored whenever you turn off or quit AetherNotch</div></div><label class="sw"><input id="c-tbn" type="checkbox" onchange="opt('HideNativeTaskbar',this.checked)"><span></span></label></div>
        </div>

        <div class="sec-lbl">Visibility &amp; Auto-Hide</div>
        <div class="card-grid-3" id="grid-tbvis">
          <button class="vcard" data-v="smart" onclick="opt('TaskbarVisibility','smart')"><div class="v-title">Smart Dodge</div><div class="v-desc">Visible on desktop; hides when a window maximizes and shows on hover.</div></button>
          <button class="vcard" data-v="autohide" onclick="opt('TaskbarVisibility','autohide')"><div class="v-title">Auto-Hide</div><div class="v-desc">Hidden when not in use; springs up smoothly when you hover the edge.</div></button>
          <button class="vcard" data-v="always" onclick="opt('TaskbarVisibility','always')"><div class="v-title">Always Show</div><div class="v-desc">Stay floating on screen at all times.</div></button>
        </div>

        <div class="sec-lbl">Dock Styling</div>
        <div class="group">
          <div class="row"><div><div class="row-t">Hover animation</div><div class="row-d">macOS-style lift and scale when hovering app icons</div></div><div class="seg" id="seg-tbhov"><button data-v="magnify" onclick="opt('TaskbarHoverEffect','magnify')">Magnify</button><button data-v="subtle" onclick="opt('TaskbarHoverEffect','subtle')">Subtle</button><button data-v="off" onclick="opt('TaskbarHoverEffect','off')">Off</button></div></div>
          <div class="row"><div><div class="row-t">Screen edge</div></div><div class="seg" id="seg-tbe"><button data-v="bottom" onclick="opt('TaskbarEdge','bottom')">Bottom</button><button data-v="top" onclick="opt('TaskbarEdge','top')">Top</button></div></div>
          <div class="row"><div><div class="row-t">Icon size</div></div><div class="rng"><input id="r-tis" type="range" min="28" max="48" step="2" oninput="txt('v-tis',this.value+' px');opt('TaskbarIconSize',+this.value)"><span id="v-tis" class="badge">36 px</span></div></div>
          <div class="row"><div><div class="row-t">Corner radius</div></div><div class="rng"><input id="r-tcr" type="range" min="8" max="28" oninput="txt('v-tcr',this.value+' px');opt('TaskbarCornerRadius',+this.value)"><span id="v-tcr" class="badge">18 px</span></div></div>
          <div class="row"><div><div class="row-t">Opacity</div></div><div class="rng"><input id="r-top" type="range" min="50" max="100" oninput="txt('v-top',this.value+'%');opt('TaskbarOpacity',+this.value)"><span id="v-top" class="badge">94%</span></div></div>
        </div>
      </section>

      <section id="p-widgets" class="page">
        <div style="display:flex;justify-content:space-between;align-items:center">
          <div><h1>Desktop Widgets</h1><div class="page-sub">Drag any widget anywhere on your desktop • Hover a widget to move or remove it.</div></div>
          <button class="btn-g" onclick="send({cmd:'openWidgetsFolder'})">Open Folder</button>
        </div>
        <div class="group" style="margin-bottom:14px">
          <div class="row"><div><div class="row-t">Lock widgets (Click-through)</div><div class="row-d">Prevent accidental drags once your desktop layout is set</div></div><label class="sw"><input id="c-wlock" type="checkbox" onchange="opt('WidgetsLocked',this.checked)"><span></span></label></div>
        </div>
        <div class="grid-cards" id="w-grid"></div>
      </section>

      <section id="p-plugins" class="page">
        <div style="display:flex;justify-content:space-between;align-items:center">
          <div><h1>Plugin Store</h1><div class="page-sub">Sandboxed JSON-over-stdio plugins with explicit permission checks.</div></div>
          <div style="display:flex;gap:8px"><button class="btn-g" onclick="send({cmd:'refreshPlugins'})">Refresh</button><button class="btn-g" onclick="send({cmd:'openPluginsFolder'})">Open Folder</button></div>
        </div>
        <div class="grid-cards" id="p-grid" style="margin-top:12px"></div>
      </section>

      <section id="p-about" class="page">
        <h1>About AetherNotch</h1>
        <div class="page-sub">100% free, local-first, zero-account, MIT open-source Windows desktop suite.</div>
        <img class="banner-img" src="data:image/jpeg;base64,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" alt="AetherNotch Cozy Cat" />
        <div class="group">
          <div class="row"><div><div class="row-t">Version</div><div class="row-d">v4.0.0 • Unified Obsidian WebView2 Engine (.NET 9)</div></div><span class="badge">MIT</span></div>
          <div class="row"><div><div class="row-t">Author</div><div class="row-d">Devansh (@Devansh171021)</div></div><button class="btn-w" onclick="send({cmd:'openGithub'})">View on GitHub</button></div>
        </div>
      </section>
    </main>
  </div>

<script>
const send = o => window.chrome?.webview?.postMessage(JSON.stringify(o));
const opt = (key, val) => send({ cmd: 'setOpt', key, val });
const txt = (id, t) => { const e = document.getElementById(id); if (e) e.textContent = t; };
const EDGE_COLORS = ['#f27a2e','#ffffff','#38bdf8','#a78bfa','#f472b6','#34d399','#fbbf24','#ef4444'];
const MOD_META = [
  ['home','Home','Overview bento: vitals, weather, timer, now playing, quick tools'],
  ['system','System & Audio','CPU, RAM, network, master volume, per-app mixer, output switcher'],
  ['media','Media','Now playing album art, lyrics, controls & 20-band WASAPI spectrum'],
  ['timers','Timers','Pomodoro, stopwatch & quick focus presets'],
  ['clipboard','Clipboard','Searchable text & link clipboard history'],
  ['files','File Shelf','Drag-and-drop temporary file parking'],
  ['weather','Weather','Live local weather, humidity & wind'],
  ['units','Units Converter','Instant length, weight, data, speed & time conversions'],
  ['notes','Notes & Tools','Auto-saved notes + Color Picker, OCR, Draw, Coffee, Voice Memo'],
  ['plugins','Plugins','Declarative tiles from installed open-source plugins']
];

let pvMode = 'resting';
let lastCfg = null;

document.querySelectorAll('.nav-btn').forEach(b => b.onclick = () => {
  document.querySelectorAll('.nav-btn').forEach(x => x.classList.remove('active'));
  document.querySelectorAll('.page').forEach(x => x.classList.remove('active'));
  b.classList.add('active');
  document.getElementById('p-' + b.dataset.p).classList.add('active');
});

window.addEventListener('keydown', e => {
  if (e.ctrlKey && e.key.toLowerCase() === 'k') { e.preventDefault(); document.getElementById('q-search').focus(); }
});

function filterSettings(q) {
  q = (q || '').trim().toLowerCase();
  if (!q) return;
  const pages = Array.from(document.querySelectorAll('.page'));
  const hit = pages.find(p => p.textContent.toLowerCase().includes(q));
  if (hit) {
    const id = hit.id.replace('p-', '');
    document.querySelectorAll('.nav-btn').forEach(x => x.classList.toggle('active', x.dataset.p === id));
    pages.forEach(x => x.classList.toggle('active', x === hit));
  }
}

function setSeg(id, v) { const el = document.getElementById(id); if (!el) return; el.querySelectorAll('button').forEach(b => b.classList.toggle('active', b.dataset.v === String(v))); }
function setCards(id, v) { const el = document.getElementById(id); if (!el) return; el.querySelectorAll('.vcard').forEach(b => b.classList.toggle('active', b.dataset.v === String(v))); }

function renderPreview() {
  if (!lastCfg) return;
  const p = document.getElementById('pv-pill');
  const seg = document.getElementById('seg-pv');
  seg.children[0].classList.toggle('active', pvMode === 'resting');
  seg.children[1].classList.toggle('active', pvMode === 'open');
  p.style.marginTop = lastCfg.NotchStyle === 'island' ? '10px' : '0';
  p.style.borderColor = lastCfg.EdgeLightEnabled ? (lastCfg.EdgeLightColor || '#f27a2e') : 'rgba(255,255,255,0.16)';
  if (pvMode === 'open') {
    p.style.width = '360px'; p.style.height = '106px'; p.style.borderRadius = lastCfg.NotchStyle === 'island' ? '18px' : '0 0 18px 18px';
    p.innerHTML = `<div style="width:100%;height:100%;display:flex;flex-direction:column;justify-content:space-between;padding:10px 0">
      <div style="display:flex;justify-content:space-between;font-size:11px"><span>Home • Overview</span><span style="color:#22c55e">100%</span></div>
      <div style="display:grid;grid-template-columns:1fr 1fr 1fr;gap:6px"><div style="background:#18181f;border-radius:8px;height:36px"></div><div style="background:#18181f;border-radius:8px;height:36px"></div><div style="background:#18181f;border-radius:8px;height:36px"></div></div>
      <div style="display:flex;justify-content:center;gap:8px"><span style="width:14px;height:14px;border-radius:50%;background:#fff"></span><span style="width:14px;height:14px;border-radius:50%;background:#2b2b35"></span><span style="width:14px;height:14px;border-radius:50%;background:#2b2b35"></span><span style="width:14px;height:14px;border-radius:50%;background:#2b2b35"></span></div>
    </div>`;
  } else {
    p.style.width = '210px'; p.style.height = '28px'; p.style.borderRadius = lastCfg.NotchStyle === 'island' ? '99px' : '0 0 14px 14px';
    p.innerHTML = lastCfg.EnableEyes
      ? `<div style="width:100%;text-align:center;color:${lastCfg.EyesStyle==='jade'?'#34d399':'#f59e0b'}">● ●</div>`
      : `<span>${lastCfg.EnableCatPet?'🐱 ':''}12:45 PM</span><span style="color:#22c55e">100%</span>`;
  }
}

window.hydrateState = st => {
  const c = st.config; lastCfg = c;
  document.documentElement.style.setProperty('--accent', st.accentHex || '#f27a2e');

  document.getElementById('c-start').checked = c.LaunchAtStartup;
  document.getElementById('c-launch').checked = c.EnableLauncher;
  setSeg('seg-tf', c.TimeFormat); setSeg('seg-tu', c.TempUnit);
  document.getElementById('r-hd').value = c.HoverOpenDelayMs; txt('v-hd', c.HoverOpenDelayMs + ' ms');
  document.getElementById('r-cd').value = c.CloseDelayMs; txt('v-cd', c.CloseDelayMs + ' ms');

  setCards('grid-vis', c.VisibilityMode); setCards('grid-max', c.MaximizedBehavior); setCards('grid-style', c.NotchStyle);
  document.getElementById('sel-shape').value = c.NotchShape;
  document.getElementById('r-sz').value = c.NotchSizePercent; txt('v-sz', c.NotchSizePercent + '%');
  setSeg('seg-open', c.OpensOn);
  document.getElementById('c-island').checked = c.EnableDynamicIsland;
  document.getElementById('c-fs').checked = c.HideOnFullscreen;
  document.getElementById('c-ev').checked = c.ShowEventsOverApps;
  document.getElementById('c-scr').checked = c.ScrollSwitchesTabs;
  document.getElementById('c-pet').checked = c.EnableCatPet;
  document.getElementById('c-eyes').checked = c.EnableEyes;
  setCards('grid-eyes', c.EyesStyle);
  document.getElementById('c-ct').checked = c.ShowClosedTime;
  document.getElementById('c-cd').checked = c.ShowClosedDate;
  document.getElementById('c-cb').checked = c.ShowClosedBattery;
  document.getElementById('c-cm').checked = c.ShowClosedNowPlaying;
  document.getElementById('c-cp').checked = c.ShowClosedPrivacy;

  document.getElementById('c-edge').checked = c.EdgeLightEnabled;
  setCards('grid-edge', c.EdgeLightStyle);
  document.getElementById('edge-dots').innerHTML = EDGE_COLORS.map(col => `<span class="cdot ${c.EdgeLightColor===col?'active':''}" style="background:${col}" onclick="opt('EdgeLightColor','${col}')"></span>`).join('')
    + `<input type="color" value="${c.EdgeLightColor||'#f27a2e'}" style="width:24px;height:24px;border:none;background:transparent;cursor:pointer" onchange="opt('EdgeLightColor',this.value)">`;
  document.getElementById('r-ei').value = c.EdgeLightIntensity; txt('v-ei', c.EdgeLightIntensity + '%');
  setSeg('seg-es', c.EdgeLightSpeed); setSeg('seg-ew', c.EdgeLightWhen);

  setCards('grid-theme', c.ThemePreset);
  document.getElementById('r-op').value = c.ClosedOpacity; txt('v-op', c.ClosedOpacity + '%');
  document.getElementById('c-out').checked = c.OutlineEnabled;
  setSeg('seg-ow', c.OutlineWidth);
  document.getElementById('c-wp').checked = c.TintOutlineFromWallpaper;
  setSeg('seg-sh', c.ShadowDepth);
  renderPreview();

  const mods = c.EnabledModules || [];
  document.getElementById('mod-list').innerHTML = MOD_META.map(([id,t,d]) =>
    `<div class="row"><div><div class="row-t">${t}</div><div class="row-d">${d}</div></div><label class="sw"><input type="checkbox" ${mods.includes(id)?'checked':''} onchange="send({cmd:'toggleModule',id:'${id}'})"><span></span></label></div>`
  ).join('');

  document.getElementById('c-tb').checked = c.EnableCustomTaskbar;
  document.getElementById('c-tbn').checked = c.HideNativeTaskbar;
  setCards('grid-tbvis', c.TaskbarVisibility);
  setSeg('seg-tbhov', c.TaskbarHoverEffect);
  setSeg('seg-tbe', c.TaskbarEdge);
  document.getElementById('r-tis').value = c.TaskbarIconSize; txt('v-tis', c.TaskbarIconSize + ' px');
  document.getElementById('r-tcr').value = c.TaskbarCornerRadius; txt('v-tcr', c.TaskbarCornerRadius + ' px');
  document.getElementById('r-top').value = c.TaskbarOpacity; txt('v-top', c.TaskbarOpacity + '%');

  document.getElementById('c-wlock').checked = c.WidgetsLocked;
  document.getElementById('w-grid').innerHTML = st.widgets.map(w => `
    <div class="icard ${w.active?'active':''}">
      <div><div style="font-size:10px;color:var(--muted);text-transform:uppercase;font-weight:700">${w.category}</div><div style="font-size:13.5px;font-weight:700;margin-top:2px">${w.name}</div><div class="v-desc" style="margin-top:3px">${w.description}</div></div>
      <button class="${w.active?'btn-w':'btn-g'}" onclick="send({cmd:'toggleWidget',id:'${w.id}'})">${w.active?'Active on Desktop ✓':'+ Add to Desktop'}</button>
    </div>`).join('');

  document.getElementById('p-grid').innerHTML = st.plugins.length === 0
    ? `<div class="v-desc">No remote plugins loaded yet. Click Refresh or drop a plugin folder inside Plugins Folder.</div>`
    : st.plugins.map(p => `
      <div class="icard ${p.installed?'active':''}">
        <div><div style="font-size:10px;color:var(--muted);text-transform:uppercase;font-weight:700">${p.category} • v${p.version}</div><div style="font-size:13.5px;font-weight:700;margin-top:2px">${p.name}</div><div class="v-desc" style="margin-top:3px">by ${p.author} • perms: ${p.perms}</div></div>
        <button class="${p.installed?'btn-w':'btn-g'}" onclick="send({cmd:'installPlugin',id:'${p.id}'})">${p.installed?'Installed ✓':'1-Click Install'}</button>
      </div>`).join('');
};

window.addEventListener('DOMContentLoaded', () => send({ cmd: 'ready' }));
</script>
</body>
</html>
""";
}
