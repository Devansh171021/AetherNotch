using System.IO;

namespace AetherNotch.App.Widgets;

public record WidgetDefinition(string Id, string Name, string Category, string Description, double DefaultW, double DefaultH, string Html);

public static class WidgetCatalog
{
    public static string WidgetsDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "AetherNotch", "widgets");

    private const string BaseHead = """
<!DOCTYPE html><html><head><meta charset="utf-8"><style>
*{box-sizing:border-box;margin:0;padding:0;user-select:none;font-family:'Segoe UI',system-ui,sans-serif}
html,body{width:100%;height:100%;overflow:hidden;background:transparent;color:#f8fafc}
.glass{width:100%;height:100%;border-radius:20px;background:rgba(12,14,20,0.72);backdrop-filter:blur(22px);border:1px solid rgba(255,255,255,0.14);padding:16px;display:flex;flex-direction:column;justify-content:center;position:relative;overflow:hidden}
.muted{color:rgba(255,255,255,0.58)}
</style></head><body>
""";

    public static readonly List<WidgetDefinition> BuiltIn = new()
    {
        new("monolith", "Monolith", "Clocks", "Tall stacked greeting, bold weekday, and two crisp hairlines.", 240, 175, BaseHead + """
<div class="glass" style="align-items:center;text-align:center;gap:6px">
  <div id="gr" class="muted" style="font-size:10px;letter-spacing:3px;text-transform:uppercase">GOOD EVENING</div>
  <div style="width:42px;height:1px;background:rgba(255,255,255,0.22)"></div>
  <div id="day" style="font-size:28px;font-weight:800;letter-spacing:4px">SUNDAY</div>
  <div style="width:42px;height:1px;background:rgba(255,255,255,0.22)"></div>
  <div id="dt" class="muted" style="font-size:11px;letter-spacing:1.5px">DEC 6 • 22:55</div>
</div>
<script>window.onAetherUpdate=d=>{const h=new Date().getHours();document.getElementById('gr').textContent=h<12?'GOOD MORNING':h<18?'GOOD AFTERNOON':'GOOD EVENING';document.getElementById('day').textContent=d.weekday.toUpperCase();document.getElementById('dt').textContent=d.shortDate+' • '+d.time;};</script></body></html>
"""),

        new("weekday-script", "Weekday Script", "Clocks", "Oversized time with cursive script weekday overlaid across the center.", 290, 150, BaseHead + """
<div class="glass" style="align-items:center;text-align:center;background:transparent;border:none;backdrop-filter:none">
  <div style="position:relative;display:inline-flex;align-items:center;justify-content:center">
    <div id="tm" style="font-size:66px;font-weight:800;letter-spacing:-2px;color:rgba(255,255,255,0.92);text-shadow:0 6px 24px rgba(0,0,0,0.45)">22:55</div>
    <div id="wd" style="position:absolute;font-family:'Segoe Script','Brush Script MT',cursive;font-size:32px;color:var(--acc,#38bdf8);text-shadow:0 2px 14px rgba(0,0,0,0.75)">Sunday</div>
  </div>
  <div id="dt" style="font-size:11px;letter-spacing:2.5px;text-transform:uppercase;color:rgba(255,255,255,0.75);margin-top:-4px">6 DECEMBER 2026</div>
</div>
<script>window.onAetherUpdate=d=>{document.documentElement.style.setProperty('--acc',d.accent);document.getElementById('tm').textContent=d.time;document.getElementById('wd').textContent=d.weekday;document.getElementById('dt').textContent=d.fullDate.toUpperCase();};</script></body></html>
"""),

        new("orbit", "Orbit", "Clocks", "Minimal analog glass clock with glowing accent second hand.", 180, 180, BaseHead + """
<div class="glass" style="border-radius:50%;padding:0;align-items:center;justify-content:center">
  <canvas id="c" width="180" height="180"></canvas>
</div>
<script>
let acc='#fbbf24';
window.onAetherUpdate=d=>{acc=d.accent;};
const ctx=document.getElementById('c').getContext('2d');
function draw(){
  ctx.clearRect(0,0,180,180);
  for(let i=0;i<12;i++){const a=i*Math.PI/6;ctx.strokeStyle='rgba(255,255,255,0.35)';ctx.lineWidth=i%3===0?2.2:1;ctx.beginPath();ctx.moveTo(90+Math.cos(a)*72,90+Math.sin(a)*72);ctx.lineTo(90+Math.cos(a)*80,90+Math.sin(a)*80);ctx.stroke();}
  const now=new Date(),s=now.getSeconds()+now.getMilliseconds()/1000,m=now.getMinutes()+s/60,h=(now.getHours()%12)+m/60;
  const hand=(ang,len,w,col)=>{ctx.strokeStyle=col;ctx.lineWidth=w;ctx.lineCap='round';ctx.beginPath();ctx.moveTo(90,90);ctx.lineTo(90+Math.cos(ang-Math.PI/2)*len,90+Math.sin(ang-Math.PI/2)*len);ctx.stroke();};
  hand(h*Math.PI/6,42,3.6,'#ffffff');hand(m*Math.PI/30,60,2.4,'rgba(255,255,255,0.85)');hand(s*Math.PI/30,68,1.5,acc);
  ctx.fillStyle=acc;ctx.beginPath();ctx.arc(90,90,3.5,0,Math.PI*2);ctx.fill();
  requestAnimationFrame(draw);
}
draw();
</script></body></html>
"""),

        new("greeting", "Greeting", "Clocks", "Editorial greeting with live time and date.", 290, 130, BaseHead + """
<div class="glass" style="gap:4px">
  <div id="gr" style="font-size:20px;font-family:Georgia,serif;font-style:italic;color:#fff">Good evening, Devansh.</div>
  <div id="sub" class="muted" style="font-size:12px">Sunday, Dec 6 • 22:55</div>
</div>
<script>window.onAetherUpdate=d=>{const h=new Date().getHours();document.getElementById('gr').textContent=(h<12?'Good morning':h<18?'Good afternoon':'Good evening')+', Devansh.';document.getElementById('sub').textContent=d.weekday+', '+d.shortDate+' • '+d.time;};</script></body></html>
"""),

        new("horizon", "Horizon", "Clocks", "Ultra-clean large display clock with full date underneath.", 270, 130, BaseHead + """
<div class="glass" style="align-items:center;text-align:center;background:transparent;border:none;backdrop-filter:none">
  <div id="tm" style="font-size:58px;font-weight:300;letter-spacing:-1px;text-shadow:0 4px 20px rgba(0,0,0,0.45)">22:55</div>
  <div id="dt" style="font-size:12px;color:rgba(255,255,255,0.78);margin-top:-2px">Sunday, 6 December</div>
</div>
<script>window.onAetherUpdate=d=>{document.getElementById('tm').textContent=d.time;document.getElementById('dt').textContent=d.weekday+', '+d.shortDate;};</script></body></html>
"""),

        new("neo-tokyo", "Neo Tokyo Clock", "Clocks", "Japanese Katakana minimalist desktop clock.", 260, 130, BaseHead + """
<div class="glass" style="align-items:center;text-align:center;gap:4px">
  <div id="jp" style="font-size:24px;font-weight:700;letter-spacing:6px;color:var(--acc,#38bdf8)">ニチヨウビ</div>
  <div id="tm" style="font-size:15px;font-weight:600;letter-spacing:3px">22:55</div>
  <div id="dt" class="muted" style="font-size:10px;letter-spacing:2px">2026.12.06</div>
</div>
<script>const jpDays=['ニチヨウビ','ゲツヨウビ','カヨウビ','スイヨウビ','モクヨウビ','キンヨウビ','ドヨウビ'];window.onAetherUpdate=d=>{document.documentElement.style.setProperty('--acc',d.accent);document.getElementById('jp').textContent=jpDays[new Date().getDay()];document.getElementById('tm').textContent=d.time;document.getElementById('dt').textContent=d.isoDate;};</script></body></html>
"""),

        new("vitals", "Vitals", "System", "CPU, RAM, and Day-Progress rendered as three glowing rings.", 290, 130, BaseHead + """
<div class="glass" style="flex-direction:row;align-items:center;justify-content:space-around">
  <div style="text-align:center"><svg width="68" height="68" viewBox="0 0 68 68"><circle cx="34" cy="34" r="28" fill="none" stroke="rgba(255,255,255,0.12)" stroke-width="5"/><circle id="rCpu" cx="34" cy="34" r="28" fill="none" stroke="#38bdf8" stroke-width="5" stroke-linecap="round" stroke-dasharray="176" stroke-dashoffset="120" transform="rotate(-90 34 34)"/><text id="tCpu" x="34" y="38" text-anchor="middle" fill="#fff" font-size="13" font-weight="700">18%</text></svg><div class="muted" style="font-size:10px;margin-top:2px">CPU</div></div>
  <div style="text-align:center"><svg width="68" height="68" viewBox="0 0 68 68"><circle cx="34" cy="34" r="28" fill="none" stroke="rgba(255,255,255,0.12)" stroke-width="5"/><circle id="rRam" cx="34" cy="34" r="28" fill="none" stroke="#a78bfa" stroke-width="5" stroke-linecap="round" stroke-dasharray="176" stroke-dashoffset="100" transform="rotate(-90 34 34)"/><text id="tRam" x="34" y="38" text-anchor="middle" fill="#fff" font-size="13" font-weight="700">42%</text></svg><div class="muted" style="font-size:10px;margin-top:2px">RAM</div></div>
  <div style="text-align:center"><svg width="68" height="68" viewBox="0 0 68 68"><circle cx="34" cy="34" r="28" fill="none" stroke="rgba(255,255,255,0.12)" stroke-width="5"/><circle id="rDay" cx="34" cy="34" r="28" fill="none" stroke="#34d399" stroke-width="5" stroke-linecap="round" stroke-dasharray="176" stroke-dashoffset="40" transform="rotate(-90 34 34)"/><text id="tDay" x="34" y="38" text-anchor="middle" fill="#fff" font-size="13" font-weight="700">78%</text></svg><div class="muted" style="font-size:10px;margin-top:2px">DAY</div></div>
</div>
<script>window.onAetherUpdate=d=>{const set=(id,tid,p,c)=>{document.getElementById(id).style.strokeDashoffset=(176*(1-Math.min(100,Math.max(0,p))/100)).toFixed(1);if(c)document.getElementById(id).style.stroke=c;document.getElementById(tid).textContent=Math.round(p)+'%';};set('rCpu','tCpu',d.cpu,d.accent);set('rRam','tRam',d.ram);set('rDay','tDay',d.dayProgress);};</script></body></html>
"""),

        new("telemetry", "Telemetry", "System", "CPU & RAM gauges with a live scrolling network sparkline.", 310, 165, BaseHead + """
<div class="glass" style="justify-content:space-between;gap:8px">
  <div style="display:flex;justify-content:space-between;font-size:10px;letter-spacing:1.5px" class="muted"><span>TELEMETRY</span><span id="up">ONLINE</span></div>
  <div style="display:flex;gap:14px">
    <div><div class="muted" style="font-size:10px">CPU</div><div id="cpu" style="font-size:22px;font-weight:700">14%</div></div>
    <div><div class="muted" style="font-size:10px">RAM</div><div id="ram" style="font-size:22px;font-weight:700">42%</div></div>
    <div style="margin-left:auto;text-align:right"><div class="muted" style="font-size:10px">NET</div><div id="net" style="font-size:14px;font-weight:700;color:var(--acc,#38bdf8)">0 KB/s</div></div>
  </div>
  <svg width="100%" height="46" viewBox="0 0 260 46"><polyline id="sp" fill="none" stroke="#38bdf8" stroke-width="2" points="0,42 260,42"/></svg>
</div>
<script>const pts=Array(26).fill(4);window.onAetherUpdate=d=>{document.documentElement.style.setProperty('--acc',d.accent);document.getElementById('cpu').textContent=Math.round(d.cpu)+'%';document.getElementById('ram').textContent=Math.round(d.ram)+'%';document.getElementById('net').textContent=Math.round(d.netDown)+' KB/s';pts.push(Math.min(44,Math.max(3,d.cpu*0.42)));if(pts.length>26)pts.shift();const sp=document.getElementById('sp');sp.setAttribute('stroke',d.accent);sp.setAttribute('points',pts.map((v,i)=>`${i*10.4},${45-v}`).join(' '));};</script></body></html>
"""),

        new("year-progress", "Year Progress", "Productivity", "Shows day of the year and how much of the year remains.", 280, 110, BaseHead + """
<div class="glass" style="gap:10px">
  <div style="display:flex;justify-content:space-between;align-items:baseline">
    <div id="dy" style="font-size:20px;font-weight:700">Day 340</div>
    <div id="pct" style="font-size:12px;font-weight:700;color:var(--acc,#38bdf8)">93% of 2026</div>
  </div>
  <div style="width:100%;height:7px;border-radius:99px;background:rgba(255,255,255,0.14);overflow:hidden">
    <div id="bar" style="height:100%;width:93%;border-radius:99px;background:var(--acc,#38bdf8);transition:width .4s"></div>
  </div>
</div>
<script>window.onAetherUpdate=d=>{document.documentElement.style.setProperty('--acc',d.accent);document.getElementById('dy').textContent='Day '+d.dayOfYear;document.getElementById('pct').textContent=d.yearProgress.toFixed(1)+'% of '+new Date().getFullYear();document.getElementById('bar').style.width=d.yearProgress+'%';};</script></body></html>
"""),

        new("aurora-player", "Aurora Player Wide", "Media", "Blurred aurora glass now-playing strip with live equalizer.", 340, 104, BaseHead + """
<div class="glass" style="flex-direction:row;align-items:center;gap:14px;background:linear-gradient(125deg,rgba(15,18,28,0.86),rgba(56,189,248,0.22))">
  <div style="width:54px;height:54px;border-radius:12px;background:var(--acc,#38bdf8);display:flex;align-items:center;justify-content:center;font-size:24px;color:#0b0c10;font-weight:800;flex-shrink:0">♪</div>
  <div style="min-width:0;flex:1">
    <div id="ttl" style="font-size:14px;font-weight:700;white-space:nowrap;overflow:hidden;text-overflow:ellipsis">Nothing Playing</div>
    <div id="art" class="muted" style="font-size:11px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis">Play Spotify or YouTube</div>
    <div id="lyr" style="font-size:10px;color:var(--acc,#38bdf8);margin-top:3px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis"></div>
  </div>
</div>
<script>window.onAetherUpdate=d=>{document.documentElement.style.setProperty('--acc',d.accent);document.getElementById('ttl').textContent=d.media.hasSession?d.media.title:'Nothing Playing';document.getElementById('art').textContent=d.media.hasSession?(d.media.artist||'Now Playing'):'Play Spotify or YouTube';document.getElementById('lyr').textContent=d.media.lyric||'';};</script></body></html>
"""),

        new("halo", "Halo", "Media", "360° circular audio-reactive ring with radar sweep and center clock.", 210, 210, BaseHead + """
<div class="glass" style="border-radius:50%;padding:0;align-items:center;justify-content:center;background:rgba(10,12,18,0.68)">
  <canvas id="c" width="210" height="210"></canvas>
  <div id="tm" style="position:absolute;font-size:22px;font-weight:700;letter-spacing:1px">22:55</div>
</div>
<script>
let acc='#38bdf8',spec=Array(32).fill(0),ang=0;
window.onAetherUpdate=d=>{acc=d.accent;if(d.spectrum)spec=d.spectrum;document.getElementById('tm').textContent=d.time;};
const ctx=document.getElementById('c').getContext('2d');
function loop(){
  ctx.clearRect(0,0,210,210);
  ang+=0.018;
  const bars=32;
  for(let i=0;i<bars;i++){
    const a=(i/bars)*Math.PI*2;
    const amp=4+(spec[i]||0)*34;
    ctx.strokeStyle=acc;ctx.lineWidth=2.4;ctx.lineCap='round';
    ctx.beginPath();
    ctx.moveTo(105+Math.cos(a)*64,105+Math.sin(a)*64);
    ctx.lineTo(105+Math.cos(a)*(64+amp),105+Math.sin(a)*(64+amp));
    ctx.stroke();
  }
  ctx.strokeStyle='rgba(255,255,255,0.22)';ctx.lineWidth=1.5;ctx.beginPath();ctx.arc(105,105,58,ang,ang+1.2);ctx.stroke();
  requestAnimationFrame(loop);
}
loop();
</script></body></html>
"""),

        new("calendar-card", "Calendar Card", "Productivity", "Glass card with oversized today's date and month/year.", 190, 175, BaseHead + """
<div class="glass" style="justify-content:space-between">
  <div id="mo" style="font-size:11px;font-weight:700;letter-spacing:2px;color:var(--acc,#38bdf8);text-transform:uppercase">DECEMBER 2026</div>
  <div id="num" style="font-size:62px;font-weight:800;line-height:1">6</div>
  <div id="wd" class="muted" style="font-size:12px;font-weight:600">Sunday</div>
</div>
<script>window.onAetherUpdate=d=>{document.documentElement.style.setProperty('--acc',d.accent);const now=new Date();document.getElementById('mo').textContent=now.toLocaleDateString(undefined,{month:'long',year:'numeric'}).toUpperCase();document.getElementById('num').textContent=now.getDate();document.getElementById('wd').textContent=d.weekday;};</script></body></html>
"""),

        new("todo", "To-Do", "Productivity", "Interactive glass checklist — type a task, press Enter, click to strike off.", 250, 195, BaseHead + """
<div class="glass" style="justify-content:flex-start;gap:8px">
  <div style="font-size:10px;font-weight:700;letter-spacing:2px" class="muted">TO-DO</div>
  <input id="inp" placeholder="Add task & press Enter..." style="width:100%;background:rgba(255,255,255,0.08);border:1px solid rgba(255,255,255,0.12);border-radius:8px;padding:6px 8px;color:#fff;font-size:11px;outline:none;user-select:text"/>
  <div id="list" style="display:flex;flex-direction:column;gap:5px;overflow:auto;flex:1"></div>
</div>
<script>
let items=JSON.parse(localStorage.getItem('aether_todo')||'[{"t":"Ship AetherNotch v2.0","d":false}]');
function save(){localStorage.setItem('aether_todo',JSON.stringify(items));render();}
function render(){const l=document.getElementById('list');l.innerHTML='';items.forEach((it,i)=>{const row=document.createElement('div');row.style='display:flex;align-items:center;gap:6px;font-size:11.5px;cursor:pointer;padding:3px 4px;border-radius:6px;background:rgba(255,255,255,0.04)';row.innerHTML=`<span style="color:${it.d?'#34d399':'#9ca3af'}">${it.d?'✓':'○'}</span><span style="flex:1;${it.d?'text-decoration:line-through;opacity:.5':''}">${it.t}</span>`;row.onclick=()=>{items[i].d=!items[i].d;save();};l.appendChild(row);});}
document.getElementById('inp').addEventListener('keydown',e=>{if(e.key==='Enter'&&e.target.value.trim()){items.unshift({t:e.target.value.trim(),d:false});e.target.value='';save();}});
render();
</script></body></html>
""")
    };

    public static void EnsureExtractedToDisk()
    {
        try
        {
            Directory.CreateDirectory(WidgetsDir);
            foreach (var w in BuiltIn)
            {
                string dir = Path.Combine(WidgetsDir, w.Id);
                Directory.CreateDirectory(dir);
                string htmlPath = Path.Combine(dir, "index.html");
                File.WriteAllText(htmlPath, w.Html);
            }
        }
        catch { }
    }
}
