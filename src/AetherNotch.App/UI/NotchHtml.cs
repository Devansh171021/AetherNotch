namespace AetherNotch.App.UI;

public static class NotchHtml
{
    public const string Content = """
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8" />
<style>
  :root {
    --bg: #09090b;
    --card: #121216;
    --card-hi: #18181d;
    --border: rgba(255,255,255,0.085);
    --text: #f4f4f6;
    --muted: #8b8f9c;
    --accent: #f27a2e;
    --edge: #f27a2e;
    --edge-op: 0.75;
    --edge-dur: 3.4s;
    --outline-w: 1px;
    --shadow: 0 18px 46px rgba(0,0,0,0.62);
  }
  * { box-sizing: border-box; margin: 0; padding: 0; user-select: none; font-family: 'Segoe UI Variable', 'Segoe UI', system-ui, sans-serif; }
  html, body { width: 100%; height: 100%; background: transparent; overflow: hidden; display: flex; justify-content: center; align-items: flex-start; color: var(--text); }

  /* Shell Container + Animated Edge Light */
  .shell-wrap {
    position: relative;
    transition: all 0.26s cubic-bezier(0.22, 1.12, 0.36, 1);
    margin-top: 0;
  }
  .shell-wrap.island { margin-top: 8px; }
  .shell-wrap.edge-on::before {
    content: "";
    position: absolute;
    inset: -1.5px;
    border-radius: inherit;
    padding: 1.5px;
    background: conic-gradient(from var(--ang, 0deg), transparent 0deg, var(--edge) 45deg, transparent 105deg);
    -webkit-mask: linear-gradient(#fff 0 0) content-box, linear-gradient(#fff 0 0);
    -webkit-mask-composite: xor;
    mask-composite: exclude;
    opacity: var(--edge-op);
    animation: spinEdge var(--edge-dur) linear infinite;
    pointer-events: none;
  }
  .shell-wrap.edge-twin::before {
    background: conic-gradient(from var(--ang, 0deg), transparent 0deg, var(--edge) 35deg, transparent 90deg, transparent 180deg, var(--edge) 215deg, transparent 270deg);
  }
  .shell-wrap.edge-breathe::before {
    background: var(--edge);
    animation: breatheEdge var(--edge-dur) ease-in-out infinite;
  }
  @property --ang { syntax: '<angle>'; inherits: false; initial-value: 0deg; }
  @keyframes spinEdge { to { --ang: 360deg; } }
  @keyframes breatheEdge { 0%,100% { opacity: 0.14; } 50% { opacity: var(--edge-op); } }

  .shell {
    position: relative;
    background: var(--bg);
    border: var(--outline-w) solid var(--border);
    box-shadow: var(--shadow);
    overflow: hidden;
    transition: all 0.24s cubic-bezier(0.22, 1.12, 0.36, 1);
  }

  /* Resting / Compact / Arrow / Banner states */
  .state-arrow { width: 76px; height: 18px; border-radius: 0 0 10px 10px; display: flex; align-items: center; justify-content: center; cursor: pointer; }
  .state-compact { width: 176px; height: 26px; border-radius: 0 0 13px 13px; display: flex; align-items: center; justify-content: space-between; padding: 0 14px; font-size: 11px; font-weight: 600; cursor: pointer; }
  .state-resting { width: 292px; height: 34px; border-radius: 0 0 16px 16px; display: flex; align-items: center; justify-content: space-between; padding: 0 14px; font-size: 11.5px; font-weight: 600; cursor: pointer; }
  .shell-wrap.island .state-resting { border-radius: 17px; }
  .shell-wrap.island .state-compact { border-radius: 13px; }
  .state-banner { width: 344px; height: 50px; border-radius: 0 0 18px 18px; display: flex; align-items: center; gap: 11px; padding: 0 16px; }
  .shell-wrap.island .state-banner { border-radius: 22px; }

  .state-expanded {
    width: 676px; height: 364px; border-radius: 0 0 24px 24px;
    display: flex; flex-direction: column; padding: 12px 16px 10px;
  }
  .shell-wrap.island .state-expanded { border-radius: 24px; }

  /* Theme Silver */
  body.light { --bg: rgba(244,244,246,0.96); --card: rgba(255,255,255,0.88); --card-hi: #ffffff; --border: rgba(15,23,42,0.12); --text: #0f172a; --muted: #64748b; }

  /* Cat Eyes */
  .eyes-wrap { display: inline-flex; align-items: center; gap: 10px; }
  .eye { width: 15px; height: 15px; border-radius: 50%; background: #fff; position: relative; overflow: hidden; transition: transform 0.15s; }
  .eye.amber { background: #f59e0b; border-radius: 55% 45% 55% 45%; }
  .eye.jade { background: #34d399; border-radius: 55% 45% 55% 45%; }
  .eye.bubble { width: 17px; height: 17px; }
  .pupil { width: 7px; height: 7px; border-radius: 50%; background: #09090b; position: absolute; left: 4px; top: 4px; transition: transform 0.08s linear; }
  .eye.amber .pupil, .eye.jade .pupil { width: 4px; height: 11px; border-radius: 99px; left: 5.5px; top: 2px; }
  .eyes-wrap.squint .eye { transform: scaleY(0.45); }

  /* Battery pill */
  .bat-pill { display: inline-flex; align-items: center; gap: 5px; font-size: 11px; font-weight: 600; color: var(--text); }
  .bat-box { width: 22px; height: 11px; border: 1.5px solid rgba(255,255,255,0.45); border-radius: 3px; padding: 1.5px; position: relative; }
  body.light .bat-box { border-color: rgba(15,23,42,0.45); }
  .bat-fill { height: 100%; border-radius: 1.5px; background: #22c55e; transition: width 0.3s; }
  .dot { width: 6px; height: 6px; border-radius: 50%; display: inline-block; }

  /* Expanded Header */
  .exp-head { display: flex; align-items: center; justify-content: space-between; margin-bottom: 10px; height: 24px; flex-shrink: 0; }
  .exp-title { display: flex; align-items: center; gap: 7px; font-size: 12.5px; font-weight: 700; }
  .exp-sub { font-size: 11.5px; font-weight: 500; color: var(--muted); }
  .exp-actions { display: flex; align-items: center; gap: 6px; }
  .icon-sm {
    width: 24px; height: 24px; border-radius: 7px; border: 1px solid transparent; background: transparent;
    color: var(--muted); cursor: pointer; display: inline-flex; align-items: center; justify-content: center;
    transition: all 0.14s;
  }
  .icon-sm:hover, .icon-sm.active { background: rgba(255,255,255,0.09); color: var(--text); border-color: var(--border); }
  .icon-sm svg { width: 13px; height: 13px; stroke: currentColor; fill: none; stroke-width: 1.9; stroke-linecap: round; stroke-linejoin: round; }

  /* Module Content Area */
  .exp-body { flex: 1; min-height: 0; overflow: hidden; position: relative; }
  .mod-pane { display: none; width: 100%; height: 100%; animation: modIn 0.18s ease; }
  .mod-pane.active { display: flex; flex-direction: column; }
  @keyframes modIn { from { opacity: 0; transform: translateY(4px); } to { opacity: 1; transform: translateY(0); } }

  /* Bento Cards */
  .bento-2x3 { display: grid; grid-template-columns: 1fr 1fr 1fr; grid-template-rows: 1fr 1fr; gap: 9px; height: 100%; }
  .bento-2 { display: grid; grid-template-columns: 1fr 1fr; gap: 9px; height: 100%; }
  .card {
    background: var(--card); border: 1px solid var(--border); border-radius: 14px; padding: 11px 13px;
    display: flex; flex-direction: column; justify-content: space-between; overflow: hidden; min-height: 0;
  }
  .card-lbl { font-size: 10px; font-weight: 700; letter-spacing: 0.7px; color: var(--muted); text-transform: uppercase; display: flex; justify-content: space-between; align-items: center; }
  .big-num { font-size: 24px; font-weight: 700; letter-spacing: -0.6px; font-variant-numeric: tabular-nums; }
  .sub-txt { font-size: 11px; color: var(--muted); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }

  /* Controls */
  .pill-btn {
    border: 1px solid var(--border); background: rgba(255,255,255,0.06); color: var(--text);
    padding: 5px 11px; border-radius: 99px; font-size: 11px; font-weight: 600; cursor: pointer; transition: all 0.14s;
  }
  .pill-btn:hover { background: rgba(255,255,255,0.13); }
  .pill-btn.primary { background: #fff; color: #09090b; border-color: #fff; }
  .pill-btn.accent { background: var(--accent); color: #09090b; border-color: var(--accent); }
  input[type=range] { accent-color: #fff; width: 100%; cursor: pointer; }
  input[type=text], input[type=number], textarea, select {
    background: rgba(255,255,255,0.05); border: 1px solid var(--border); border-radius: 9px;
    color: var(--text); padding: 6px 9px; font-size: 11.5px; outline: none; user-select: text;
  }
  textarea { resize: none; width: 100%; height: 100%; line-height: 1.45; }

  .scroll-list { overflow-y: auto; flex: 1; display: flex; flex-direction: column; gap: 5px; padding-right: 3px; }
  .scroll-list::-webkit-scrollbar { width: 4px; }
  .scroll-list::-webkit-scrollbar-thumb { background: rgba(255,255,255,0.16); border-radius: 99px; }
  .list-item {
    display: flex; align-items: center; justify-content: space-between; gap: 8px;
    padding: 7px 10px; border-radius: 9px; background: rgba(255,255,255,0.035);
    border: 1px solid transparent; font-size: 11.5px; cursor: pointer; transition: all 0.12s;
  }
  .list-item:hover { background: rgba(255,255,255,0.08); border-color: var(--border); }

  /* Vayr Bottom Icon Dock inside the Island */
  .dock-bar {
    margin-top: 10px; height: 36px; flex-shrink: 0;
    display: flex; align-items: center; justify-content: center; gap: 6px;
    padding: 0 8px; border-top: 1px solid rgba(255,255,255,0.06);
  }
  .dock-item {
    width: 28px; height: 28px; border-radius: 50%; border: none; background: transparent;
    color: var(--muted); cursor: pointer; display: inline-flex; align-items: center; justify-content: center;
    transition: all 0.16s cubic-bezier(0.22, 1.2, 0.36, 1); position: relative;
  }
  .dock-item:hover { color: var(--text); background: rgba(255,255,255,0.09); transform: translateY(-1px); }
  .dock-item.active { background: #ffffff; color: #09090b; box-shadow: 0 4px 14px rgba(255,255,255,0.22); }
  body.light .dock-item.active { background: #0f172a; color: #fff; }
  .dock-item svg { width: 14px; height: 14px; stroke: currentColor; fill: none; stroke-width: 1.9; stroke-linecap: round; stroke-linejoin: round; }

  /* Visualizer bars */
  .spec-row { display: flex; align-items: flex-end; gap: 3px; height: 34px; }
  .spec-bar { flex: 1; background: var(--accent); border-radius: 3px; min-height: 3px; transition: height 0.08s linear; }
</style>
</head>
<body>
  <div id="wrap" class="shell-wrap">
    <div id="shell" class="shell state-resting">
      <!-- Populated dynamically based on mode -->
      <div id="closed-view" style="width:100%;height:100%;display:flex;align-items:center;justify-content:space-between;"></div>

      <div id="expanded-view" style="display:none;width:100%;height:100%;flex-direction:column;">
        <div class="exp-head">
          <div class="exp-title"><span id="mod-title">Home</span><span class="exp-sub" id="mod-sub">Overview</span></div>
          <div class="exp-actions">
            <div class="bat-pill" id="exp-bat"></div>
            <button class="icon-sm" id="btn-pin" title="Pin Island (Ctrl+Alt+N)" onclick="send({cmd:'togglePin'})">
              <svg viewBox="0 0 24 24"><path d="M12 17v5"/><path d="M9 10.76a2 2 0 0 1-1.11 1.79l-1.78.9A2 2 0 0 0 5 15.24V16a1 1 0 0 0 1 1h12a1 1 0 0 0 1-1v-.76a2 2 0 0 0-1.11-1.79l-1.78-.9A2 2 0 0 1 15 10.76V7a1 1 0 0 1 1-1 2 2 0 0 0 0-4H8a2 2 0 0 0 0 4 1 1 0 0 1 1 1z"/></svg>
            </button>
            <button class="icon-sm" title="Settings" onclick="send({cmd:'openSettings'})">
              <svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="3"/><path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 0 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 0 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 0 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 0 1 0-4h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 0 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 0 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 0 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9c.26.6.85 1 1.51 1H21a2 2 0 0 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1z"/></svg>
            </button>
          </div>
        </div>

        <div class="exp-body">
          <!-- HOME -->
          <div id="pane-home" class="mod-pane active">
            <div class="bento-2x3">
              <div class="card">
                <div class="card-lbl"><span>Vitals</span><span id="h-net">0 KB/s</span></div>
                <div style="display:flex;justify-content:space-around;align-items:center;margin-top:4px">
                  <div style="text-align:center"><div id="h-cpu" style="font-size:18px;font-weight:700">12%</div><div class="sub-txt">CPU</div></div>
                  <div style="text-align:center"><div id="h-ram" style="font-size:18px;font-weight:700">48%</div><div class="sub-txt">RAM</div></div>
                  <div style="text-align:center"><div id="h-bat" style="font-size:18px;font-weight:700">100%</div><div class="sub-txt">BAT</div></div>
                </div>
              </div>
              <div class="card">
                <div class="card-lbl"><span>Now Playing</span><span id="h-mstat">Idle</span></div>
                <div id="h-mtitle" style="font-size:13px;font-weight:700;white-space:nowrap;overflow:hidden;text-overflow:ellipsis">No media</div>
                <div style="display:flex;gap:6px;align-items:center">
                  <button class="pill-btn" onclick="send({cmd:'mediaPrev'})">⏮</button>
                  <button class="pill-btn primary" id="h-play" onclick="send({cmd:'mediaPlayPause'})">▶</button>
                  <button class="pill-btn" onclick="send({cmd:'mediaNext'})">⏭</button>
                </div>
              </div>
              <div class="card">
                <div class="card-lbl"><span>Weather</span><span id="h-wcity">Local</span></div>
                <div style="display:flex;align-items:baseline;gap:8px"><span id="h-wtemp" class="big-num">28°</span><span id="h-wdesc" class="sub-txt">Clear</span></div>
                <div id="h-whilo" class="sub-txt">H 31° • L 23°</div>
              </div>
              <div class="card">
                <div class="card-lbl"><span>Focus Timer</span><span id="h-tstat">Ready</span></div>
                <div id="h-timer" class="big-num">25:00</div>
                <div style="display:flex;gap:6px">
                  <button class="pill-btn primary" id="h-tbtn" onclick="send({cmd:'timerToggle'})">Start</button>
                  <button class="pill-btn" onclick="send({cmd:'timerReset'})">Reset</button>
                </div>
              </div>
              <div class="card">
                <div class="card-lbl"><span>Clipboard</span><span id="h-ccount">0 items</span></div>
                <div id="h-clast" class="sub-txt" style="white-space:normal;display:-webkit-box;-webkit-line-clamp:2;-webkit-box-orient:vertical;color:var(--text)">Copy text anywhere to save here</div>
                <button class="pill-btn" style="align-self:flex-start" onclick="switchMod('clipboard')">Open History</button>
              </div>
              <div class="card">
                <div class="card-lbl"><span>Quick Tools</span><span>Local</span></div>
                <div style="display:flex;flex-wrap:wrap;gap:5px">
                  <button class="pill-btn" onclick="send({cmd:'tool',name:'color'})">Picker</button>
                  <button class="pill-btn" onclick="send({cmd:'tool',name:'ocr'})">OCR</button>
                  <button class="pill-btn" onclick="send({cmd:'tool',name:'draw'})">Draw</button>
                  <button class="pill-btn" id="h-coffee" onclick="send({cmd:'tool',name:'coffee'})">Coffee</button>
                </div>
              </div>
            </div>
          </div>

          <!-- SYSTEM & AUDIO -->
          <div id="pane-system" class="mod-pane">
            <div class="bento-2">
              <div class="card">
                <div class="card-lbl"><span>System &amp; Master Audio</span><span id="s-volpct">80%</span></div>
                <div style="display:flex;justify-content:space-between;margin:4px 0">
                  <div><div id="s-cpu" class="big-num">12%</div><div class="sub-txt">CPU Load</div></div>
                  <div><div id="s-ram" class="big-num">48%</div><div class="sub-txt">Memory</div></div>
                  <div><div id="s-down" class="big-num" style="font-size:17px">0 KB/s</div><div class="sub-txt">Net Down</div></div>
                </div>
                <div style="display:flex;align-items:center;gap:8px;margin-top:4px">
                  <button class="pill-btn" id="s-mute" onclick="send({cmd:'toggleMute'})">🔊</button>
                  <input id="s-master" type="range" min="0" max="100" oninput="send({cmd:'setMasterVol',val:+this.value})">
                </div>
                <div class="card-lbl" style="margin-top:8px"><span>Output Device</span></div>
                <div id="s-outputs" class="scroll-list" style="max-height:76px;margin-top:4px"></div>
              </div>
              <div class="card">
                <div class="card-lbl"><span>Per-App Audio Mixer</span><span>WASAPI</span></div>
                <div id="s-apps" class="scroll-list" style="margin-top:6px"></div>
              </div>
            </div>
          </div>

          <!-- MEDIA -->
          <div id="pane-media" class="mod-pane">
            <div class="card" style="height:100%;flex-direction:row;gap:16px;align-items:center">
              <div id="m-artwrap" style="width:126px;height:126px;border-radius:14px;background:#1c1c22;border:1px solid var(--border);overflow:hidden;flex-shrink:0;display:flex;align-items:center;justify-content:center;font-size:32px;color:var(--muted)">♪</div>
              <div style="flex:1;min-width:0;display:flex;flex-direction:column;gap:8px;height:100%;justify-content:center">
                <div id="m-title" style="font-size:17px;font-weight:700;white-space:nowrap;overflow:hidden;text-overflow:ellipsis">Nothing Playing</div>
                <div id="m-artist" class="sub-txt" style="font-size:12.5px">Play Spotify, YouTube, or any media app</div>
                <div id="m-lyric" style="font-size:11.5px;color:var(--accent);font-style:italic;min-height:16px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis"></div>
                <div id="m-spec" class="spec-row"></div>
                <div style="display:flex;gap:8px;align-items:center">
                  <button class="pill-btn" onclick="send({cmd:'mediaPrev'})">⏮ Prev</button>
                  <button class="pill-btn primary" id="m-play" onclick="send({cmd:'mediaPlayPause'})">▶ Play</button>
                  <button class="pill-btn" onclick="send({cmd:'mediaNext'})">Next ⏭</button>
                </div>
              </div>
            </div>
          </div>

          <!-- TIMERS -->
          <div id="pane-timers" class="mod-pane">
            <div style="display:grid;grid-template-columns:130px 1fr 170px;gap:10px;height:100%">
              <div class="card" style="justify-content:flex-start;gap:6px">
                <div class="card-lbl"><span>Mode</span></div>
                <button class="pill-btn primary" onclick="send({cmd:'timerPreset',mode:'timer',mins:25})">Pomodoro</button>
                <button class="pill-btn" onclick="send({cmd:'timerPreset',mode:'stopwatch',mins:0})">Stopwatch</button>
                <button class="pill-btn" onclick="send({cmd:'timerPreset',mode:'timer',mins:5})">Quick 5m</button>
              </div>
              <div class="card" style="align-items:center;justify-content:center;gap:10px">
                <div id="t-big" style="font-size:44px;font-weight:700;letter-spacing:-1px;font-variant-numeric:tabular-nums">25:00</div>
                <div style="display:flex;gap:8px">
                  <button class="pill-btn primary" id="t-btn" onclick="send({cmd:'timerToggle'})">Start</button>
                  <button class="pill-btn" onclick="send({cmd:'timerReset'})">Reset</button>
                </div>
              </div>
              <div class="card" style="justify-content:flex-start;gap:6px">
                <div class="card-lbl"><span>Presets</span></div>
                <button class="pill-btn" onclick="send({cmd:'timerPreset',mode:'timer',mins:25})">Focus 25m</button>
                <button class="pill-btn" onclick="send({cmd:'timerPreset',mode:'timer',mins:5})">Short 5m</button>
                <button class="pill-btn" onclick="send({cmd:'timerPreset',mode:'timer',mins:15})">Long 15m</button>
                <button class="pill-btn" onclick="send({cmd:'timerPreset',mode:'timer',mins:45})">Deep 45m</button>
              </div>
            </div>
          </div>

          <!-- CLIPBOARD -->
          <div id="pane-clipboard" class="mod-pane">
            <div class="card" style="height:100%;gap:8px">
              <div style="display:flex;gap:8px;align-items:center">
                <input id="c-search" type="text" placeholder="Search clipboard history..." style="flex:1" oninput="renderClipboard()">
                <button class="pill-btn" onclick="clipFilter='all';renderClipboard()">All</button>
                <button class="pill-btn" onclick="clipFilter='link';renderClipboard()">Links</button>
              </div>
              <div id="c-list" class="scroll-list"></div>
            </div>
          </div>

          <!-- FILE SHELF -->
          <div id="pane-files" class="mod-pane">
            <div class="card" style="height:100%;gap:8px">
              <div style="display:flex;justify-content:space-between;align-items:center">
                <span class="sub-txt">Drop any files onto the island to park them here</span>
                <div style="display:flex;gap:6px">
                  <button class="pill-btn" onclick="send({cmd:'browseFiles'})">Browse</button>
                  <button class="pill-btn" onclick="send({cmd:'clearFiles'})">Clear</button>
                </div>
              </div>
              <div id="f-list" class="scroll-list"></div>
            </div>
          </div>

          <!-- WEATHER -->
          <div id="pane-weather" class="mod-pane">
            <div class="bento-2">
              <div class="card" style="justify-content:center;gap:6px">
                <div id="w-city" class="card-lbl">Local Weather</div>
                <div id="w-temp" style="font-size:48px;font-weight:700;letter-spacing:-1.5px">28°C</div>
                <div id="w-desc" style="font-size:13px;color:var(--text)">Clear</div>
                <div id="w-hilo" class="sub-txt">High 31° • Low 23°</div>
              </div>
              <div class="card" style="justify-content:space-around">
                <div class="card-lbl"><span>Conditions</span><span>Live</span></div>
                <div style="display:flex;justify-content:space-between"><span class="sub-txt">Humidity</span><strong id="w-hum">62%</strong></div>
                <div style="display:flex;justify-content:space-between"><span class="sub-txt">Wind</span><strong id="w-wind">11 km/h</strong></div>
                <div style="display:flex;justify-content:space-between"><span class="sub-txt">Status</span><strong>Updated automatically</strong></div>
              </div>
            </div>
          </div>

          <!-- UNITS CONVERTER -->
          <div id="pane-units" class="mod-pane">
            <div style="display:grid;grid-template-columns:120px 1fr;gap:10px;height:100%">
              <div class="card" style="justify-content:flex-start;gap:4px;overflow-y:auto" id="u-cats"></div>
              <div class="card" style="gap:8px">
                <div style="display:flex;gap:8px">
                  <input id="u-val" type="number" value="1" style="width:110px" oninput="renderUnits()">
                  <select id="u-from" style="flex:1" onchange="renderUnits()"></select>
                </div>
                <div id="u-out" class="scroll-list"></div>
              </div>
            </div>
          </div>

          <!-- NOTES & TOOLS -->
          <div id="pane-notes" class="mod-pane">
            <div class="bento-2">
              <div class="card" style="gap:6px">
                <div class="card-lbl"><span>Scratchpad Notes</span><span>Auto-saved</span></div>
                <textarea id="n-box" placeholder="Type quick notes here..." oninput="send({cmd:'saveNotes',text:this.value})"></textarea>
              </div>
              <div class="card" style="justify-content:flex-start;gap:8px">
                <div class="card-lbl"><span>Screen &amp; Productivity Tools</span></div>
                <button class="list-item" onclick="send({cmd:'tool',name:'color'})"><span>Color Picker (HEX/RGB)</span><span class="sub-txt">Ctrl+Alt+P</span></button>
                <button class="list-item" onclick="send({cmd:'tool',name:'ocr'})"><span>Offline Screen OCR</span><span class="sub-txt">Ctrl+Alt+T</span></button>
                <button class="list-item" onclick="send({cmd:'tool',name:'draw'})"><span>Draw on Screen</span><span class="sub-txt">Ctrl+Alt+D</span></button>
                <button class="list-item" onclick="send({cmd:'tool',name:'memo'})"><span id="t-memo">Voice Memo Recorder</span><span class="sub-txt">WAV</span></button>
                <button class="list-item" onclick="send({cmd:'tool',name:'coffee'})"><span id="t-coffee">Coffee Stay-Awake</span><span class="sub-txt">Awake</span></button>
              </div>
            </div>
          </div>

          <!-- PLUGINS -->
          <div id="pane-plugins" class="mod-pane">
            <div class="card" style="height:100%;gap:8px">
              <div class="card-lbl"><span>Installed Plugins</span><button class="pill-btn" onclick="send({cmd:'openSettings'})">Open Store</button></div>
              <div id="p-list" class="scroll-list"></div>
            </div>
          </div>
        </div>

        <!-- VAYR-STYLE BOTTOM ICON DOCK -->
        <div class="dock-bar" id="dock-bar"></div>
      </div>
    </div>
  </div>

<script>
const send = obj => window.chrome?.webview?.postMessage(JSON.stringify(obj));

const MODS = [
  { id:'home', title:'Home', sub:'Overview', svg:'<path d="M3 10.5 12 3l9 7.5V20a1 1 0 0 1-1 1h-5v-6H9v6H4a1 1 0 0 1-1-1z"/>' },
  { id:'system', title:'System', sub:'Vitals & Audio Mixer', svg:'<rect x="4" y="4" width="16" height="16" rx="2"/><rect x="9" y="9" width="6" height="6"/>' },
  { id:'media', title:'Media', sub:'Now Playing & Spectrum', svg:'<path d="M9 18V5l12-2v13"/><circle cx="6" cy="18" r="3"/><circle cx="18" cy="16" r="3"/>' },
  { id:'timers', title:'Timers', sub:'Pomodoro & Stopwatch', svg:'<circle cx="12" cy="13" r="8"/><path d="M12 9v4l2.5 2"/><path d="M9 2h6"/>' },
  { id:'clipboard', title:'Clipboard', sub:'Searchable History', svg:'<rect x="8" y="2" width="8" height="4" rx="1"/><path d="M16 4h2a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2h2"/>' },
  { id:'files', title:'File Shelf', sub:'Parked Files', svg:'<path d="M22 19a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h5l2 3h9a2 2 0 0 1 2 2z"/>' },
  { id:'weather', title:'Weather', sub:'Local Forecast', svg:'<path d="M17.5 19H9a7 7 0 1 1 6.71-9h1.79a4.5 4.5 0 1 1 0 9Z"/>' },
  { id:'units', title:'Units', sub:'Instant Converter', svg:'<path d="M3 12h18M8 7l-5 5 5 5M16 7l5 5-5 5"/>' },
  { id:'notes', title:'Notes & Tools', sub:'Scratchpad & Screen Tools', svg:'<path d="M12 20h9"/><path d="M16.5 3.5a2.12 2.12 0 0 1 3 3L7 19l-4 1 1-4Z"/>' },
  { id:'plugins', title:'Plugins', sub:'Open Ecosystem', svg:'<path d="M12 2v4M12 18v4M4.93 4.93l2.83 2.83M16.24 16.24l2.83 2.83M2 12h4M18 12h4"/>' }
];

let activeMod = 'home';
let enabledMods = MODS.map(m => m.id);
let lastState = null;
let clipFilter = 'all';
let notesSynced = false;

function buildDock() {
  const bar = document.getElementById('dock-bar');
  bar.innerHTML = MODS.filter(m => enabledMods.includes(m.id)).map(m =>
    `<button class="dock-item ${m.id===activeMod?'active':''}" title="${m.title}" onclick="switchMod('${m.id}')"><svg viewBox="0 0 24 24">${m.svg}</svg></button>`
  ).join('');
}

function switchMod(id) {
  activeMod = id;
  document.querySelectorAll('.mod-pane').forEach(p => p.classList.toggle('active', p.id === 'pane-' + id));
  const m = MODS.find(x => x.id === id) || MODS[0];
  document.getElementById('mod-title').textContent = m.title;
  document.getElementById('mod-sub').textContent = m.sub;
  buildDock();
}

// Mouse wheel tab switching (Shift+Wheel adjusts master volume)
let lastWheel = 0;
window.addEventListener('wheel', e => {
  if (!lastState || lastState.mode !== 'expanded') return;
  if (e.shiftKey) {
    const nv = Math.min(100, Math.max(0, (lastState.audio.master || 50) + (e.deltaY < 0 ? 5 : -5)));
    send({ cmd: 'setMasterVol', val: nv });
    e.preventDefault();
    return;
  }
  if (!lastState.config.ScrollSwitchesTabs) return;
  const now = Date.now();
  if (now - lastWheel < 180) return;
  lastWheel = now;
  const list = MODS.map(m => m.id).filter(id => enabledMods.includes(id));
  const idx = list.indexOf(activeMod);
  const next = list[(idx + (e.deltaY > 0 ? 1 : -1) + list.length) % list.length];
  switchMod(next);
}, { passive: false });

// Eye tracking
window.setEyePos = (nx, ny, near) => {
  const ew = document.getElementById('cat-eyes');
  if (!ew) return;
  ew.classList.toggle('squint', !!near);
  ew.querySelectorAll('.pupil').forEach(p => { p.style.transform = `translate(${(nx*3.5).toFixed(1)}px, ${(ny*3.5).toFixed(1)}px)`; });
};

// Units Converter
const UNIT_DEFS = {
  Length: { Meters:1, Kilometers:1000, Centimeters:0.01, Millimeters:0.001, Feet:0.3048, Inches:0.0254, Miles:1609.344 },
  Weight: { Kilograms:1, Grams:0.001, Pounds:0.453592, Ounces:0.0283495 },
  Data: { Megabytes:1, Kilobytes:0.00097656, Gigabytes:1024, Terabytes:1048576 },
  Speed: { 'km/h':1, 'm/s':3.6, 'mph':1.60934, 'knots':1.852 },
  Time: { Seconds:1, Minutes:60, Hours:3600, Days:86400 }
};
let uCat = 'Length';
function initUnits() {
  document.getElementById('u-cats').innerHTML = Object.keys(UNIT_DEFS).map(k =>
    `<button class="pill-btn ${k===uCat?'primary':''}" style="text-align:left" onclick="uCat='${k}';initUnits()">${k}</button>`
  ).join('');
  const sel = document.getElementById('u-from');
  sel.innerHTML = Object.keys(UNIT_DEFS[uCat]).map(u => `<option value="${u}">${u}</option>`).join('');
  renderUnits();
}
function renderUnits() {
  const val = parseFloat(document.getElementById('u-val').value) || 0;
  const from = document.getElementById('u-from').value;
  const map = UNIT_DEFS[uCat];
  const base = val * (map[from] || 1);
  document.getElementById('u-out').innerHTML = Object.entries(map).map(([k, f]) => {
    const r = +(base / f).toPrecision(6);
    return `<div class="list-item" onclick="send({cmd:'copyText',text:'${r} ${k}'})"><span>${k}</span><strong>${r}</strong></div>`;
  }).join('');
}

function renderClipboard() {
  if (!lastState) return;
  const q = (document.getElementById('c-search').value || '').toLowerCase();
  const items = (lastState.clipboard || []).filter(t => {
    if (clipFilter === 'link' && !t.startsWith('http')) return false;
    return !q || t.toLowerCase().includes(q);
  });
  document.getElementById('c-list').innerHTML = items.length === 0
    ? `<div class="sub-txt" style="padding:12px">No clipboard items match</div>`
    : items.map(t => `<div class="list-item" onclick='send({cmd:"copyText",text:${JSON.stringify(t)}})'><span style="overflow:hidden;text-overflow:ellipsis;white-space:nowrap">${t.replace(/</g,'&lt;')}</span><span class="sub-txt">Copy</span></div>`).join('');
}

function fmtSec(s) { return String(Math.floor(s/60)).padStart(2,'0') + ':' + String(s%60).padStart(2,'0'); }

window.updateNotch = st => {
  lastState = st;
  const c = st.config;
  document.body.classList.toggle('light', c.ThemePreset === 'silver');
  document.documentElement.style.setProperty('--accent', st.accent || '#f27a2e');
  document.documentElement.style.setProperty('--edge', c.EdgeLightColor || st.accent || '#f27a2e');
  document.documentElement.style.setProperty('--edge-op', (c.EdgeLightIntensity || 80) / 100);
  document.documentElement.style.setProperty('--edge-dur', c.EdgeLightSpeed === 'fast' ? '1.8s' : (c.EdgeLightSpeed === 'slow' ? '5.5s' : '3.4s'));
  document.documentElement.style.setProperty('--outline-w', c.OutlineEnabled ? (c.OutlineWidth || 1) + 'px' : '0px');

  const wrap = document.getElementById('wrap');
  const shell = document.getElementById('shell');
  wrap.className = 'shell-wrap' + (c.NotchStyle === 'island' ? ' island' : '');
  const showEdge = c.EdgeLightEnabled && (c.EdgeLightWhen === 'always' || st.mode === 'expanded' || st.mode === 'banner');
  if (showEdge) {
    wrap.classList.add('edge-on');
    if (c.EdgeLightStyle === 'twin') wrap.classList.add('edge-twin');
    if (c.EdgeLightStyle === 'breathe') wrap.classList.add('edge-breathe');
  }

  const closedView = document.getElementById('closed-view');
  const expView = document.getElementById('expanded-view');

  if (st.mode === 'expanded') {
    shell.className = 'shell state-expanded';
    closedView.style.display = 'none';
    expView.style.display = 'flex';
  } else {
    closedView.style.display = 'flex';
    expView.style.display = 'none';
    if (st.mode === 'arrow') {
      shell.className = 'shell state-arrow';
      closedView.innerHTML = `<div style="width:100%;text-align:center;font-size:10px;color:var(--muted)" onclick="send({cmd:'openClick'})">⌄</div>`;
    } else if (st.mode === 'banner') {
      shell.className = 'shell state-banner';
      closedView.innerHTML = `<span class="dot" style="width:9px;height:9px;background:${st.banner.color};flex-shrink:0"></span><div style="min-width:0"><div style="font-size:12px;font-weight:700">${st.banner.title}</div><div class="sub-txt">${st.banner.sub}</div></div>`;
    } else if (st.mode === 'compact') {
      shell.className = 'shell state-compact';
      closedView.innerHTML = `<span onclick="send({cmd:'openClick'})">${c.ShowClosedTime ? st.time : 'Aether'}</span><span style="display:flex;align-items:center;gap:5px">${st.micActive?'<span class="dot" style="background:#f59e0b"></span>':''}${st.camActive?'<span class="dot" style="background:#22c55e"></span>':''}${c.ShowClosedBattery?`<span>${st.battery}%</span>`:''}</span>`;
    } else {
      shell.className = 'shell state-resting';
      if (c.EnableEyes) {
        const cls = c.EyesStyle || 'amber';
        closedView.innerHTML = `<div style="width:100%;display:flex;justify-content:center;align-items:center" onclick="send({cmd:'openClick'})"><div id="cat-eyes" class="eyes-wrap"><div class="eye ${cls}"><div class="pupil"></div></div><div class="eye ${cls}"><div class="pupil"></div></div></div></div>`;
      } else {
        const left = c.ShowClosedNowPlaying && st.media.has
          ? `<span style="display:flex;align-items:center;gap:6px;max-width:155px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap"><span class="dot" style="background:var(--accent)"></span>${st.media.title}</span>`
          : `<span style="display:flex;align-items:center;gap:6px">${c.EnableCatPet?'<span style="font-size:12px">🐱</span>':''}${c.ShowClosedTime?st.time:''}${c.ShowClosedDate?' <span style="color:var(--muted);font-weight:500">'+st.shortDate+'</span>':''}</span>`;
        const right = `<span class="bat-pill">${st.micActive?'<span class="dot" style="background:#f59e0b"></span>':''}${st.camActive?'<span class="dot" style="background:#22c55e"></span>':''}${c.ShowClosedBattery?`<span>${st.battery}%</span><span class="bat-box"><span class="bat-fill" style="width:${st.battery}%"></span></span>`:''}</span>`;
        closedView.innerHTML = `<div style="width:100%;display:flex;align-items:center;justify-content:space-between" onclick="send({cmd:'openClick'})">${left}${right}</div>`;
      }
    }
  }

  // Update expanded dock & live data
  enabledMods = c.EnabledModules && c.EnabledModules.length ? c.EnabledModules : MODS.map(m => m.id);
  if (!enabledMods.includes(activeMod)) activeMod = enabledMods[0];
  buildDock();

  document.getElementById('btn-pin').classList.toggle('active', !!st.pinned);
  document.getElementById('exp-bat').innerHTML = `<span>${st.battery}%</span><span class="bat-box"><span class="bat-fill" style="width:${st.battery}%"></span></span>`;

  // Home
  document.getElementById('h-cpu').textContent = st.stats.cpu + '%';
  document.getElementById('h-ram').textContent = st.stats.ram + '%';
  document.getElementById('h-bat').textContent = st.battery + '%';
  document.getElementById('h-net').textContent = st.stats.down + ' KB/s';
  document.getElementById('h-mtitle').textContent = st.media.has ? st.media.title : 'No media playing';
  document.getElementById('h-mstat').textContent = st.media.playing ? 'Playing' : 'Paused';
  document.getElementById('h-play').textContent = st.media.playing ? '⏸' : '▶';
  document.getElementById('h-wcity').textContent = st.weather.city;
  document.getElementById('h-wtemp').textContent = st.weather.temp + '°';
  document.getElementById('h-wdesc').textContent = st.weather.desc;
  document.getElementById('h-whilo').textContent = `H ${st.weather.hi}° • L ${st.weather.lo}°`;
  const tstr = fmtSec(st.timer.sec);
  document.getElementById('h-timer').textContent = tstr;
  document.getElementById('t-big').textContent = tstr;
  document.getElementById('h-tstat').textContent = st.timer.running ? 'Running' : 'Ready';
  document.getElementById('h-tbtn').textContent = st.timer.running ? 'Pause' : 'Start';
  document.getElementById('t-btn').textContent = st.timer.running ? 'Pause' : 'Start';
  document.getElementById('h-ccount').textContent = (st.clipboard || []).length + ' items';
  document.getElementById('h-clast').textContent = (st.clipboard && st.clipboard[0]) ? st.clipboard[0] : 'Copy text anywhere to save here';
  document.getElementById('h-coffee').classList.toggle('accent', !!st.coffeeOn);
  document.getElementById('t-coffee').textContent = st.coffeeOn ? 'Coffee Stay-Awake: ON' : 'Coffee Stay-Awake';
  document.getElementById('t-memo').textContent = st.memoRec ? '⏹ Stop Voice Memo' : 'Voice Memo Recorder';

  // System & Audio
  document.getElementById('s-cpu').textContent = st.stats.cpu + '%';
  document.getElementById('s-ram').textContent = st.stats.ram + '%';
  document.getElementById('s-down').textContent = st.stats.down + ' KB/s';
  document.getElementById('s-volpct').textContent = st.audio.muted ? 'Muted' : st.audio.master + '%';
  document.getElementById('s-mute').textContent = st.audio.muted ? '🔇' : '🔊';
  document.getElementById('s-master').value = st.audio.master;
  document.getElementById('s-outputs').innerHTML = (st.audio.outputs || []).map(o =>
    `<div class="list-item" style="${o.isDefault?'border-color:var(--accent);color:#fff':''}" onclick="send({cmd:'setOutput',id:'${o.id}'})"><span style="overflow:hidden;text-overflow:ellipsis;white-space:nowrap">${o.name}</span>${o.isDefault?'<span class="dot" style="background:var(--accent)"></span>':''}</div>`
  ).join('');
  document.getElementById('s-apps').innerHTML = (st.audio.apps || []).length === 0
    ? `<div class="sub-txt" style="padding:8px">No active audio apps right now</div>`
    : st.audio.apps.map(a => `<div class="list-item" style="cursor:default"><span style="width:92px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap">${a.name}</span><input type="range" min="0" max="100" value="${a.vol}" oninput="send({cmd:'setAppVol',pid:${a.pid},val:+this.value})"></div>`).join('');

  // Media
  document.getElementById('m-title').textContent = st.media.has ? st.media.title : 'Nothing Playing';
  document.getElementById('m-artist').textContent = st.media.has ? (st.media.artist || 'Now Playing') : 'Play Spotify, YouTube, or any media app';
  document.getElementById('m-lyric').textContent = st.media.lyric || '';
  document.getElementById('m-play').textContent = st.media.playing ? '⏸ Pause' : '▶ Play';
  document.getElementById('m-artwrap').innerHTML = st.media.art ? `<img src="${st.media.art}" style="width:100%;height:100%;object-fit:cover">` : '♪';
  document.getElementById('m-spec').innerHTML = (st.spectrum || []).map(v => `<div class="spec-bar" style="height:${Math.max(3, Math.round(v*34))}px"></div>`).join('');

  // Weather
  document.getElementById('w-city').textContent = st.weather.city + ' Weather';
  document.getElementById('w-temp').textContent = st.weather.temp + st.weather.unit;
  document.getElementById('w-desc').textContent = st.weather.desc;
  document.getElementById('w-hilo').textContent = `High ${st.weather.hi}° • Low ${st.weather.lo}°`;
  document.getElementById('w-hum').textContent = st.weather.hum + '%';
  document.getElementById('w-wind').textContent = st.weather.wind + ' km/h';

  // Files, Clipboard, Notes, Plugins
  document.getElementById('f-list').innerHTML = (st.files || []).length === 0
    ? `<div class="sub-txt" style="padding:14px;text-align:center">Shelf is empty — drag files onto the island or click Browse</div>`
    : st.files.map(f => `<div class="list-item" onclick='send({cmd:"openFile",path:${JSON.stringify(f.path)}})'><span>📄 ${f.name}</span><span class="sub-txt">Open</span></div>`).join('');
  renderClipboard();
  if (!notesSynced && st.notes !== undefined) { document.getElementById('n-box').value = st.notes; notesSynced = true; }
  document.getElementById('p-list').innerHTML = (st.plugins || []).length === 0
    ? `<div class="sub-txt" style="padding:12px">No active plugin tiles. Open Settings → Plugins to install from GitHub.</div>`
    : st.plugins.map(p => `<div class="list-item"><span>🧩 ${p.title}</span><span class="sub-txt">Running</span></div>`).join('');
};

window.addEventListener('DOMContentLoaded', () => { buildDock(); initUnits(); send({ cmd: 'ready' }); });
</script>
</body>
</html>
""";
}
