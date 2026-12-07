namespace AetherNotch.App.UI;

public static class TaskbarHtml
{
    public const string Content = """
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8" />
<style>
  :root {
    --bg: rgba(9, 9, 11, 0.92);
    --border: rgba(255, 255, 255, 0.11);
    --accent: #f27a2e;
    --icon-sz: 36px;
    --rad: 18px;
  }
  * { box-sizing: border-box; margin: 0; padding: 0; user-select: none; font-family: 'Segoe UI Variable', 'Segoe UI', system-ui, sans-serif; }
  html, body {
    width: 100%; height: 100%; background: transparent; overflow: hidden;
    display: flex; justify-content: center; align-items: flex-end; padding-bottom: 10px;
  }
  body.top { align-items: flex-start; padding-bottom: 0; padding-top: 10px; }
  body.light { --bg: rgba(244, 244, 246, 0.92); --border: rgba(15, 23, 42, 0.14); }

  .dock {
    display: inline-flex; align-items: center; gap: 6px; padding: 7px 11px;
    background: var(--bg); border: 1px solid var(--border); border-radius: var(--rad);
    box-shadow: 0 14px 38px rgba(0, 0, 0, 0.58), inset 0 1px 0 rgba(255, 255, 255, 0.08);
    transition: all 0.2s ease;
  }
  .sep { width: 1px; height: 24px; background: rgba(255, 255, 255, 0.14); margin: 0 4px; }
  body.light .sep { background: rgba(15, 23, 42, 0.16); }

  .app-btn {
    position: relative; width: calc(var(--icon-sz) + 8px); height: calc(var(--icon-sz) + 8px);
    border: none; background: transparent; border-radius: 12px; cursor: pointer;
    display: flex; flex-direction: column; align-items: center; justify-content: center;
    transition: transform 0.18s cubic-bezier(0.22, 1.35, 0.36, 1), background 0.15s;
  }
  .app-btn img { width: var(--icon-sz); height: var(--icon-sz); object-fit: contain; pointer-events: none; filter: drop-shadow(0 2px 5px rgba(0,0,0,0.45)); }
  .app-btn:hover { background: rgba(255, 255, 255, 0.08); }
  body.hover-magnify .app-btn:hover { transform: translateY(-7px) scale(1.24); }
  body.hover-subtle .app-btn:hover { transform: translateY(-3px) scale(1.08); }
  body.top.hover-magnify .app-btn:hover { transform: translateY(7px) scale(1.24); }
  body.top.hover-subtle .app-btn:hover { transform: translateY(3px) scale(1.08); }

  .dot-ind {
    position: absolute; bottom: 1px; width: 4px; height: 3px; border-radius: 99px;
    background: rgba(255, 255, 255, 0.42); transition: all 0.18s;
  }
  .app-btn.active .dot-ind { width: 14px; background: var(--accent); box-shadow: 0 0 8px var(--accent); }
  .app-btn.not-run .dot-ind { opacity: 0; }

  .tip {
    position: absolute; bottom: calc(100% + 10px); left: 50%; transform: translateX(-50%) translateY(4px);
    background: #121216; color: #f4f4f6; border: 1px solid rgba(255,255,255,0.12);
    padding: 4px 9px; border-radius: 8px; font-size: 11px; font-weight: 600; white-space: nowrap;
    max-width: 190px; overflow: hidden; text-overflow: ellipsis;
    opacity: 0; pointer-events: none; transition: opacity 0.14s, transform 0.14s;
    box-shadow: 0 8px 20px rgba(0,0,0,0.5);
  }
  body.top .tip { bottom: auto; top: calc(100% + 10px); }
  .app-btn:hover .tip { opacity: 1; transform: translateX(-50%) translateY(0); }

  /* Right-click mini menu */
  .ctx {
    position: fixed; z-index: 999; background: #141418; border: 1px solid rgba(255,255,255,0.14);
    border-radius: 10px; padding: 4px; display: none; flex-direction: column; gap: 2px;
    box-shadow: 0 10px 28px rgba(0,0,0,0.65); min-width: 120px;
  }
  .ctx button {
    border: none; background: transparent; color: #f4f4f6; font-size: 11.5px; font-weight: 600;
    padding: 6px 10px; border-radius: 7px; text-align: left; cursor: pointer;
  }
  .ctx button:hover { background: rgba(255,255,255,0.1); }
</style>
</head>
<body>
  <div id="dock" class="dock"></div>
  <div id="ctx" class="ctx"></div>

<script>
const send = obj => window.chrome?.webview?.postMessage(JSON.stringify(obj));
const ctx = document.getElementById('ctx');
window.addEventListener('click', () => { ctx.style.display = 'none'; });

function openCtx(e, item) {
  e.preventDefault();
  ctx.innerHTML = '';
  if (item.exe) {
    const b1 = document.createElement('button');
    b1.textContent = item.pinned ? 'Unpin from Dock' : 'Pin to Dock';
    b1.onclick = () => send({ cmd: 'pinToggle', exe: item.exe });
    ctx.appendChild(b1);
  }
  if (item.hwnd) {
    const b2 = document.createElement('button');
    b2.textContent = 'Minimize';
    b2.onclick = () => send({ cmd: 'minimize', hwnd: item.hwnd });
    ctx.appendChild(b2);
    const b3 = document.createElement('button');
    b3.textContent = 'Close Window';
    b3.style.color = '#fca5a5';
    b3.onclick = () => send({ cmd: 'closeApp', hwnd: item.hwnd });
    ctx.appendChild(b3);
  }
  ctx.style.display = 'flex';
  ctx.style.left = Math.min(window.innerWidth - 135, Math.max(8, e.clientX - 60)) + 'px';
  ctx.style.top = '4px';
}

function makeBtn(item) {
  const b = document.createElement('button');
  b.className = 'app-btn' + (item.active ? ' active' : '') + (!item.running ? ' not-run' : '');
  b.innerHTML = `<span class="tip">${item.title.replace(/</g,'&lt;')}</span><img src="${item.icon}" /><span class="dot-ind"></span>`;
  b.onclick = () => send({ cmd: 'focus', hwnd: item.hwnd, exe: item.exe });
  b.oncontextmenu = e => openCtx(e, item);
  b.onwheel = e => {
    if (item.pid > 0) {
      e.preventDefault();
      send({ cmd: 'volDelta', pid: item.pid, delta: e.deltaY < 0 ? 0.06 : -0.06 });
    }
  };
  return b;
}

window.updateDock = st => {
  const c = st.config;
  document.documentElement.style.setProperty('--accent', st.accent || '#f27a2e');
  document.documentElement.style.setProperty('--icon-sz', (c.TaskbarIconSize || 36) + 'px');
  document.documentElement.style.setProperty('--rad', (c.TaskbarCornerRadius || 18) + 'px');
  const op = Math.max(0.45, (c.TaskbarOpacity || 94) / 100);
  const isLight = c.ThemePreset === 'silver';
  document.documentElement.style.setProperty('--bg', isLight ? `rgba(244,244,246,${op})` : `rgba(9,9,11,${op})`);

  document.body.className = (c.TaskbarEdge === 'top' ? 'top ' : '')
    + (isLight ? 'light ' : '')
    + 'hover-' + (c.TaskbarHoverEffect || 'magnify');

  const dock = document.getElementById('dock');
  dock.innerHTML = '';
  (st.pinned || []).forEach(it => dock.appendChild(makeBtn(it)));
  if ((st.pinned || []).length > 0 && (st.running || []).length > 0) {
    const sep = document.createElement('div');
    sep.className = 'sep';
    dock.appendChild(sep);
  }
  (st.running || []).forEach(it => dock.appendChild(makeBtn(it)));
  if (dock.children.length === 0) {
    dock.innerHTML = '<span style="font-size:11px;color:#8b8f9c;padding:4px 10px">No running apps</span>';
  }
};

window.addEventListener('DOMContentLoaded', () => send({ cmd: 'ready' }));
</script>
</body>
</html>
""";
}
