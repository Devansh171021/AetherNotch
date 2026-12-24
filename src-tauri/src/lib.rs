mod config;
mod indexer;
mod wallpaper;
mod win32;

use config::{AppConfig, WidgetPlacement};
use serde::Serialize;
use std::fs;
use std::path::Path;
use std::process::Command;
use std::sync::Mutex;
use std::time::Duration;
use sysinfo::{Disks, Networks, System};
use tauri::menu::{Menu, MenuItem};
use tauri::tray::{MouseButton, MouseButtonState, TrayIconBuilder, TrayIconEvent};
use tauri::{AppHandle, Emitter, LogicalPosition, LogicalSize, Manager, State, WebviewUrl, WebviewWindowBuilder, WindowEvent};
use wallpaper::WallpaperInfo;
use base64::{engine::general_purpose::STANDARD as B64, Engine as _};
use win32::{BatteryStatus, DesktopState, PixelColor, RunningApp};

#[derive(Debug, Clone, Serialize)]
#[serde(rename_all = "camelCase")]
struct QuickStatus {
    master_volume: u32,
    muted: bool,
    brightness: i32,
    wifi_ssid: String,
    net_type: String,
    mic_active: bool,
    cam_active: bool,
    power_mode: String,
}

impl Default for QuickStatus {
    fn default() -> Self {
        Self {
            master_volume: 65,
            muted: false,
            brightness: 75,
            wifi_ssid: String::new(),
            net_type: "wifi".into(),
            mic_active: false,
            cam_active: false,
            power_mode: "balanced".into(),
        }
    }
}

#[derive(Debug, Clone, Serialize)]
#[serde(rename_all = "camelCase")]
struct StartEntry {
    name: String,
    path: String,
    kind: String,
}

#[derive(Debug, Clone, Serialize)]
#[serde(rename_all = "camelCase")]
struct FileIndexItem {
    name: String,
    path: String,
    folder: String,
    is_dir: bool,
    size: u64,
    modified_secs: u64,
}

#[derive(Debug, Clone, Serialize)]
#[serde(rename_all = "camelCase")]
struct WifiNetwork {
    ssid: String,
    signal: u32,
    connected: bool,
    secured: bool,
}

#[derive(Debug, Clone, Serialize)]
#[serde(rename_all = "camelCase")]
struct BtDevice {
    name: String,
    connected: bool,
    status: String,
}

struct AppState {
    config: Mutex<AppConfig>,
    wallpaper: Mutex<WallpaperInfo>,
    clipboard: Mutex<Vec<String>>,
    coffee_on: Mutex<bool>,
    media: Mutex<MediaInfo>,
    win_pinned: Mutex<Vec<(String, String, String)>>,
    quick: Mutex<QuickStatus>,
    start_catalog: Mutex<Vec<StartEntry>>,
    file_index: Mutex<Vec<FileIndexItem>>,
    indexer: indexer::SystemIndexer,
}

#[derive(Debug, Clone, Serialize, Default)]
#[serde(rename_all = "camelCase")]
struct MediaInfo {
    has_session: bool,
    is_playing: bool,
    title: String,
    artist: String,
    album_art: String,
}

#[derive(Debug, Clone, Serialize)]
#[serde(rename_all = "camelCase")]
struct AudioOutputDevice {
    id: String,
    name: String,
    active: bool,
    status: String,
}

#[derive(Clone, Serialize)]
#[serde(rename_all = "camelCase")]
struct LiveTelemetry {
    cpu: u32,
    ram: u32,
    disk_used: u32,
    net_up_kbps: u32,
    net_down_kbps: u32,
    active_app_name: String,
    battery: BatteryStatus,
    desktop: DesktopState,
    wallpaper: WallpaperInfo,
    clipboard: Vec<String>,
    coffee_on: bool,
    media: MediaInfo,
    quick: QuickStatus,
}

#[derive(Clone, Serialize)]
#[serde(rename_all = "camelCase")]
struct DockPayload {
    pinned: Vec<RunningApp>,
    running: Vec<RunningApp>,
}

#[tauri::command]
fn get_config(state: State<AppState>) -> AppConfig {
    state.config.lock().unwrap().clone()
}

#[tauri::command]
fn get_wallpaper_info(state: State<AppState>) -> WallpaperInfo {
    state.wallpaper.lock().unwrap().clone()
}

#[tauri::command]
fn refresh_wallpaper(app: AppHandle, state: State<AppState>) -> WallpaperInfo {
    let wp = wallpaper::sample_active_wallpaper();
    *state.wallpaper.lock().unwrap() = wp.clone();
    let _ = app.emit("wallpaper-changed", &wp);
    wp
}

fn top_bar_inset(cfg: &AppConfig) -> f64 {
    if cfg.enable_menubar { 34.0 } else { 0.0 }
}

#[tauri::command]
fn save_config(app: AppHandle, state: State<AppState>, cfg: AppConfig) {
    win32::set_startup_registry(cfg.launch_at_startup);
    win32::set_native_taskbar_visible(!(cfg.enable_taskbar && cfg.hide_native_taskbar));
    cfg.save();
    *state.config.lock().unwrap_or_else(|e| e.into_inner()) = cfg.clone();

    if let Some(mb) = app.get_webview_window("menubar") {
        if cfg.enable_menubar {
            position_menubar(&app, &mb, &cfg.monitor_mode, 34.0);
            let _ = mb.show();
        } else {
            let _ = mb.hide();
        }
    }
    if let Some(notch) = app.get_webview_window("notch") {
        let _ = notch.set_always_on_top(cfg.always_on_top);
        if cfg.enable_notch {
            let sz = notch.outer_size().ok();
            let mon = pick_notch_monitor(&app, &cfg.monitor_mode);
            let scale = mon.as_ref().map(|m| m.scale_factor()).unwrap_or(1.0);
            let w = sz.map(|s| s.width as f64 / scale).unwrap_or(332.0);
            let h = sz.map(|s| s.height as f64 / scale).unwrap_or(56.0);
            set_notch_bounds(app.clone(), state, w, h, 0.0);
            let _ = notch.show();
        } else {
            let _ = notch.hide();
        }
    }
    if let Some(tb) = app.get_webview_window("taskbar") {
        if cfg.enable_taskbar {
            position_taskbar(&tb, &cfg);
            let _ = tb.show();
        } else {
            let _ = tb.hide();
        }
    }
    sync_secondary_taskbars(&app, &cfg);
    for w in &cfg.active_widgets {
        if let Some(win) = app.get_webview_window(&format!("widget-{}", w.id)) {
            let _ = win.set_ignore_cursor_events(cfg.widgets_locked);
            #[cfg(windows)]
            if let Ok(hwnd) = win.hwnd() {
                win32::pin_window_to_desktop(hwnd.0 as isize as i64, cfg.widgets_pin_to_desktop);
            }
        }
    }
    let _ = app.emit("config-changed", &cfg);
}

fn pick_notch_monitor(app: &AppHandle, mode: &str) -> Option<tauri::Monitor> {
    let monitors = app.available_monitors().unwrap_or_default();
    if monitors.is_empty() {
        return app.primary_monitor().ok().flatten();
    }
    if mode == "cursor" {
        let ds = win32::get_desktop_state();
        for m in &monitors {
            let mx = m.position().x;
            let my = m.position().y;
            let mw = m.size().width as i32;
            let mh = m.size().height as i32;
            if ds.cursor_x >= mx && ds.cursor_x < mx + mw && ds.cursor_y >= my && ds.cursor_y < my + mh {
                return Some(m.clone());
            }
        }
    } else if mode == "secondary" && monitors.len() > 1 {
        let primary_name = app.primary_monitor().ok().flatten().and_then(|p| p.name().cloned());
        if let Some(sec) = monitors.iter().find(|m| m.name() != primary_name.as_ref()) {
            return Some(sec.clone());
        }
    }
    app.primary_monitor().ok().flatten().or_else(|| monitors.into_iter().next())
}

#[tauri::command]
fn set_notch_bounds(app: AppHandle, state: State<AppState>, width: f64, height: f64, top_offset: f64) {
    if let Some(notch) = app.get_webview_window("notch") {
        let (pos_pct, mode, inset) = {
            let c = state.config.lock().unwrap_or_else(|e| e.into_inner());
            (c.notch_position as f64, c.monitor_mode.clone(), top_bar_inset(&c))
        };
        if let Some(mon) = pick_notch_monitor(&app, &mode) {
            let scale = mon.scale_factor();
            let mx = mon.position().x as f64 / scale;
            let my = mon.position().y as f64 / scale;
            let sw = mon.size().width as f64 / scale;
            let center_x = (sw - width) / 2.0;
            let max_shift = (sw - width) * 0.42;
            let x = mx + (center_x + (pos_pct / 100.0) * max_shift).clamp(8.0, (sw - width - 8.0).max(8.0)).round();
            let _ = notch.set_size(LogicalSize::new(width, height));
            let _ = notch.set_position(LogicalPosition::new(x, my + inset + top_offset));
        }
    }
}

#[tauri::command]
fn open_settings(app: AppHandle) {
    if let Some(win) = app.get_webview_window("settings") {
        let _ = win.show();
        let _ = win.unminimize();
        let _ = win.set_focus();
    }
}

#[tauri::command]
fn quit_app(app: AppHandle) {
    win32::set_native_taskbar_visible(true);
    win32::set_coffee_mode(false);
    app.exit(0);
}

#[tauri::command]
fn media_action(action: String) {
    match action.as_str() {
        "prev" => win32::send_vk(0xB1),
        "playpause" => win32::send_vk(0xB3),
        "next" => win32::send_vk(0xB0),
        "volup" => win32::send_vk(0xAF),
        "voldown" => win32::send_vk(0xAE),
        "mute" => win32::send_vk(0xAD),
        _ => {}
    }
}

#[tauri::command]
fn sample_cursor_color() -> PixelColor {
    win32::sample_cursor_pixel()
}


#[derive(Debug, Clone, Serialize)]
#[serde(rename_all = "camelCase")]
struct AudioAppSession {
    pid: u32,
    name: String,
    volume: u32,
    muted: bool,
}

#[tauri::command]
fn open_ocr_overlay(app: AppHandle) {
    if let Some(w) = app.get_webview_window("ocr") {
        let _ = w.show();
        let _ = w.set_focus();
    }
}

#[tauri::command]
async fn capture_and_ocr(app: AppHandle, x: i32, y: i32, w: i32, h: i32) -> String {
    #[cfg(windows)]
    {
        use std::os::windows::process::CommandExt;
        std::thread::sleep(Duration::from_millis(120));
        let ps = format!(r#"
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$bmp = New-Object System.Drawing.Bitmap({w}, {h})
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.CopyFromScreen({x}, {y}, 0, 0, $bmp.Size)
$tmp = Join-Path $env:TEMP 'aethernotch_ocr.png'
$bmp.Save($tmp, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $bmp.Dispose()
$asTaskGeneric = ([System.WindowsRuntimeSystemExtensions].GetMethods() | ? {{ $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' }})[0]
Function Await($WinRtTask, $ResultType) {{
  $asTask = $asTaskGeneric.MakeGenericMethod($ResultType)
  $netTask = $asTask.Invoke($null, @($WinRtTask))
  $netTask.Wait(4000) | Out-Null
  $netTask.Result
}}
$file = Await ([Windows.Storage.StorageFile,Windows.Storage,ContentType=WindowsRuntime]::GetFileFromPathAsync($tmp)) ([Windows.Storage.StorageFile])
$stream = Await ($file.OpenAsync([Windows.Storage.FileAccessMode]::Read)) ([Windows.Storage.Streams.IRandomAccessStream])
$dec = Await ([Windows.Graphics.Imaging.BitmapDecoder,Windows.Graphics.Imaging,ContentType=WindowsRuntime]::CreateAsync($stream)) ([Windows.Graphics.Imaging.BitmapDecoder])
$sbmp = Await ($dec.GetSoftwareBitmapAsync()) ([Windows.Graphics.Imaging.SoftwareBitmap])
$eng = [Windows.Media.Ocr.OcrEngine,Windows.Media.Ocr,ContentType=WindowsRuntime]::TryCreateFromUserProfileLanguages()
$res = Await ($eng.RecognizeAsync($sbmp)) ([Windows.Media.Ocr.OcrResult])
Write-Output $res.Text
"#, x=x, y=y, w=w, h=h);
        if let Ok(out) = Command::new("powershell")
            .args(["-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", &ps])
            .creation_flags(0x08000000)
            .output()
        {
            let text = String::from_utf8_lossy(&out.stdout).trim().to_string();
            if !text.is_empty() {
                if let Ok(mut cb) = arboard::Clipboard::new() {
                    let _ = cb.set_text(text.clone());
                }
                let _ = app.emit("hud-event", serde_json::json!({
                    "title": "OCR Text Extracted",
                    "sub": text.chars().take(48).collect::<String>(),
                    "color": "#34d399"
                }));
                return text;
            }
        }
    }
    let _ = app.emit("hud-event", serde_json::json!({
        "title": "OCR",
        "sub": "No text detected in selected region",
        "color": "#f59e0b"
    }));
    String::new()
}

#[tauri::command]
async fn get_audio_sessions() -> Vec<AudioAppSession> {
    #[cfg(windows)]
    {
        use std::os::windows::process::CommandExt;
        let ps = r#"
$code = @'
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
public class AudioHelper {
  [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator {}
  [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IMMDeviceEnumerator { int NotImpl1(); [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppDevice); }
  [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IMMDevice { [PreserveSig] int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface); }
  [Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IAudioSessionManager2 { int NotImpl1(); int NotImpl2(); [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator SessionEnum); }
  [Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IAudioSessionEnumerator { [PreserveSig] int GetCount(out int SessionCount); [PreserveSig] int GetSession(int SessionCount, out IAudioSessionControl2 Session); }
  [Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IAudioSessionControl2 {
    int NotImpl0(); int NotImpl1(); int NotImpl2(); int NotImpl3(); int NotImpl4(); int NotImpl5(); int NotImpl6(); int NotImpl7(); int NotImpl8();
    int NotImpl9(); int NotImpl10(); [PreserveSig] int GetProcessId(out uint pRetVal);
  }
  [Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface ISimpleAudioVolume {
    [PreserveSig] int SetMasterVolume(float fLevel, ref Guid EventContext);
    [PreserveSig] int GetMasterVolume(out float pfLevel);
    [PreserveSig] int SetMute(bool bMute, ref Guid EventContext);
    [PreserveSig] int GetMute(out bool pbMute);
  }
  public static string List() {
    var lines = new List<string>();
    var seen = new HashSet<uint>();
    var en = (IMMDeviceEnumerator)(new MMDeviceEnumerator());
    IMMDevice dev; en.GetDefaultAudioEndpoint(0, 1, out dev);
    Guid iid = typeof(IAudioSessionManager2).GUID;
    object o; dev.Activate(ref iid, 23, IntPtr.Zero, out o);
    var mgr = (IAudioSessionManager2)o;
    IAudioSessionEnumerator se; mgr.GetSessionEnumerator(out se);
    int cnt; se.GetCount(out cnt);
    for (int i = 0; i < cnt; i++) {
      IAudioSessionControl2 ctl; se.GetSession(i, out ctl);
      uint pid; ctl.GetProcessId(out pid);
      if (pid == 0 || !seen.Add(pid)) continue;
      var vol = (ISimpleAudioVolume)ctl;
      float lv; bool mu; vol.GetMasterVolume(out lv); vol.GetMute(out mu);
      string name = "App";
      try { name = Process.GetProcessById((int)pid).ProcessName; } catch {}
      lines.Add(pid + "|" + name + "|" + (int)Math.Round(lv * 100) + "|" + (mu ? "1" : "0"));
    }
    return string.Join("\n", lines);
  }
}
'@
Add-Type -TypeDefinition $code -Language CSharp
[AudioHelper]::List()
"#;
        if let Ok(out) = Command::new("powershell")
            .args(["-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", ps])
            .creation_flags(0x08000000)
            .output()
        {
            let mut list = Vec::new();
            for line in String::from_utf8_lossy(&out.stdout).lines() {
                let p: Vec<&str> = line.trim().splitn(4, '|').collect();
                if p.len() == 4 {
                    if let (Ok(pid), Ok(vol)) = (p[0].parse::<u32>(), p[2].parse::<u32>()) {
                        list.push(AudioAppSession { pid, name: p[1].to_string(), volume: vol, muted: p[3] == "1" });
                    }
                }
            }
            return list;
        }
    }
    vec![]
}

#[tauri::command]
async fn set_app_volume(pid: u32, volume: u32) {
    #[cfg(windows)]
    {
        use std::os::windows::process::CommandExt;
        let lvl = (volume.min(100) as f32) / 100.0;
        let ps = format!(r#"
$code = @'
using System;
using System.Runtime.InteropServices;
public class AudioSetter {{
  [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator {{}}
  [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IMMDeviceEnumerator {{ int NotImpl1(); [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppDevice); }}
  [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IMMDevice {{ [PreserveSig] int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface); }}
  [Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IAudioSessionManager2 {{ int NotImpl1(); int NotImpl2(); [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator SessionEnum); }}
  [Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IAudioSessionEnumerator {{ [PreserveSig] int GetCount(out int SessionCount); [PreserveSig] int GetSession(int SessionCount, out IAudioSessionControl2 Session); }}
  [Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IAudioSessionControl2 {{
    int NotImpl0(); int NotImpl1(); int NotImpl2(); int NotImpl3(); int NotImpl4(); int NotImpl5(); int NotImpl6(); int NotImpl7(); int NotImpl8();
    int NotImpl9(); int NotImpl10(); [PreserveSig] int GetProcessId(out uint pRetVal);
  }}
  [Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface ISimpleAudioVolume {{
    [PreserveSig] int SetMasterVolume(float fLevel, ref Guid EventContext);
  }}
  public static void Set(uint targetPid, float level) {{
    var en = (IMMDeviceEnumerator)(new MMDeviceEnumerator());
    IMMDevice dev; en.GetDefaultAudioEndpoint(0, 1, out dev);
    Guid iid = typeof(IAudioSessionManager2).GUID;
    object o; dev.Activate(ref iid, 23, IntPtr.Zero, out o);
    var mgr = (IAudioSessionManager2)o;
    IAudioSessionEnumerator se; mgr.GetSessionEnumerator(out se);
    int cnt; se.GetCount(out cnt);
    Guid g = Guid.Empty;
    for (int i = 0; i < cnt; i++) {{
      IAudioSessionControl2 ctl; se.GetSession(i, out ctl);
      uint p; ctl.GetProcessId(out p);
      if (p == targetPid) ((ISimpleAudioVolume)ctl).SetMasterVolume(level, ref g);
    }}
  }}
}}
'@
Add-Type -TypeDefinition $code -Language CSharp
[AudioSetter]::Set({pid}, {lvl}f)
"#, pid=pid, lvl=lvl);
        let _ = Command::new("powershell")
            .args(["-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", &ps])
            .creation_flags(0x08000000)
            .output();
    }
}

#[tauri::command]
fn open_draw_overlay(app: AppHandle) {
    if let Some(d) = app.get_webview_window("draw") {
        let _ = d.show();
        let _ = d.set_focus();
    }
}

#[tauri::command]
fn save_voice_memo(data_b64: String) -> String {
    let mut dir = dirs::document_dir().unwrap_or_else(|| std::path::PathBuf::from("."));
    dir.push("AetherNotch");
    dir.push("VoiceMemos");
    let _ = fs::create_dir_all(&dir);
    let ts = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .map(|d| d.as_secs())
        .unwrap_or(0);
    let file = dir.join(format!("memo-{}.webm", ts));
    if let Ok(bytes) = B64.decode(data_b64) {
        if fs::write(&file, bytes).is_ok() {
            return file.to_string_lossy().to_string();
        }
    }
    String::new()
}

#[cfg(windows)]
fn query_smtc_media() -> MediaInfo {
    use std::os::windows::process::CommandExt;
    const CREATE_NO_WINDOW: u32 = 0x08000000;
    let ps = r#"
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$asTaskGeneric = ([System.WindowsRuntimeSystemExtensions].GetMethods() | ? { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
Function Await($WinRtTask, $ResultType) {
  $asTask = $asTaskGeneric.MakeGenericMethod($ResultType)
  $netTask = $asTask.Invoke($null, @($WinRtTask))
  $netTask.Wait(1200) | Out-Null
  $netTask.Result
}
$mgr = Await ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager,Windows.Media.Control,ContentType=WindowsRuntime]::RequestAsync()) ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager])
$s = $mgr.GetCurrentSession()
if ($null -eq $s) { Write-Output 'NONE'; exit }
$p = Await ($s.TryGetMediaPropertiesAsync()) ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionMediaProperties])
$pb = $s.GetPlaybackInfo().PlaybackStatus
$art = ''
try {
  if ($null -ne $p.Thumbnail) {
    $stream = Await ($p.Thumbnail.OpenReadAsync()) ([Windows.Storage.Streams.IRandomAccessStreamWithContentType])
    $ms = New-Object System.IO.MemoryStream
    $netStream = [System.IO.WindowsRuntimeStreamExtensions]::AsStreamForRead($stream)
    $netStream.CopyTo($ms)
    $art = 'data:image/png;base64,' + [Convert]::ToBase64String($ms.ToArray())
  }
} catch {}
Write-Output ("OK|" + $pb + "|" + $p.Title + "|" + $p.Artist + "|" + $art)
"#;
    if let Ok(out) = Command::new("powershell")
        .args(["-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", ps])
        .creation_flags(CREATE_NO_WINDOW)
        .output()
    {
        let txt = String::from_utf8_lossy(&out.stdout).trim().to_string();
        if let Some(rest) = txt.strip_prefix("OK|") {
            let parts: Vec<&str> = rest.splitn(4, '|').collect();
            if parts.len() == 4 {
                return MediaInfo {
                    has_session: true,
                    is_playing: parts[0].eq_ignore_ascii_case("Playing"),
                    title: parts[1].trim().to_string(),
                    artist: parts[2].trim().to_string(),
                    album_art: parts[3].trim().to_string(),
                };
            }
        }
    }
    MediaInfo::default()
}

#[cfg(not(windows))]
fn query_smtc_media() -> MediaInfo { MediaInfo::default() }

#[tauri::command]
fn trigger_win_start() {
    win32::send_win_key(None);
}

#[tauri::command]
fn trigger_win_search() {
    win32::send_win_key(Some(0x53)); // S
}

#[tauri::command]
fn trigger_win_notifications() {
    win32::send_win_key(Some(0x4E)); // Win+N (Notification Center & Calendar)
}

#[tauri::command]
fn trigger_win_action_bar() {
    win32::send_win_key(Some(0x41)); // Win+A (Windows 11 Action Bar / Quick Settings)
}

#[tauri::command]
fn trigger_win_tray_overflow() {
    win32::send_win_key(Some(0x42)); // Win+B (Focus System Tray / Hidden Background Apps)
    std::thread::sleep(Duration::from_millis(80));
    win32::send_vk(0x20); // Space to open Hidden Icons flyout
}

#[tauri::command]
fn trigger_show_desktop() {
    win32::send_win_key(Some(0x44)); // Win+D (Show Desktop)
}

#[tauri::command]
fn trigger_win_cast() {
    win32::send_win_key(Some(0x4B)); // Win+K (Cast / Connect)
}

#[tauri::command]
fn trigger_window_split(side: String) {
    let vk = if side == "right" { 0x27 } else { 0x25 }; // VK_RIGHT / VK_LEFT
    win32::send_win_key(Some(vk));
}

#[tauri::command]
fn trigger_screen_record() {
    win32::send_win_alt_key(0x52); // Win+Alt+R (Xbox Game Bar Record)
}

#[tauri::command]
fn trigger_stage_focus() {
    win32::stage_minimize_others();
}

#[tauri::command]
fn open_calculator() {
    #[cfg(windows)]
    { let _ = Command::new("cmd").args(["/C", "start", "", "calc.exe"]).spawn(); }
}

#[tauri::command]
fn set_menubar_height(app: AppHandle, state: State<AppState>, height: f64) {
    let mode = state.config.lock().unwrap_or_else(|e| e.into_inner()).monitor_mode.clone();
    if let Some(mb) = app.get_webview_window("menubar") {
        position_menubar(&app, &mb, &mode, height.clamp(34.0, 560.0));
    }
}

#[tauri::command]
async fn get_audio_output_devices() -> Vec<AudioOutputDevice> {
    #[cfg(windows)]
    {
        use std::os::windows::process::CommandExt;
        let ps = r#"
$code = @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
public class AudioDevList {
  [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator {}
  [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IMMDeviceEnumerator {
    [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection ppDevices);
    [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppDevice);
  }
  [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IMMDeviceCollection {
    [PreserveSig] int GetCount(out uint pcDevices);
    [PreserveSig] int Item(uint nDevice, out IMMDevice ppDevice);
  }
  [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IMMDevice {
    [PreserveSig] int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
    [PreserveSig] int OpenPropertyStore(int stgmAccess, out IPropertyStore ppProperties);
    [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);
  }
  [Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IPropertyStore {
    [PreserveSig] int GetCount(out uint cProps);
    [PreserveSig] int GetAt(uint iProp, out PROPERTYKEY pkey);
    [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT pv);
  }
  [StructLayout(LayoutKind.Sequential)] struct PROPERTYKEY { public Guid fmtid; public uint pid; }
  [StructLayout(LayoutKind.Sequential)] struct PROPVARIANT { public ushort vt; public ushort r1, r2, r3; public IntPtr val; public IntPtr val2; }
  public static string List() {
    var list = new List<string>();
    var en = (IMMDeviceEnumerator)(new MMDeviceEnumerator());
    IMMDevice defDev; string defId = "";
    if (en.GetDefaultAudioEndpoint(0, 1, out defDev) == 0 && defDev != null) defDev.GetId(out defId);
    IMMDeviceCollection col;
    if (en.EnumAudioEndpoints(0, 1, out col) != 0) return "";
    uint cnt = 0; col.GetCount(out cnt);
    var pkName = new PROPERTYKEY { fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), pid = 14 };
    for (uint i = 0; i < cnt; i++) {
      IMMDevice dev; if (col.Item(i, out dev) != 0 || dev == null) continue;
      string id = ""; dev.GetId(out id);
      string name = "Audio Output " + (i + 1);
      IPropertyStore ps;
      if (dev.OpenPropertyStore(0, out ps) == 0 && ps != null) {
        PROPVARIANT pv;
        if (ps.GetValue(ref pkName, out pv) == 0 && pv.vt == 31 && pv.val != IntPtr.Zero) {
          name = Marshal.PtrToStringUni(pv.val) ?? name;
        }
      }
      bool act = (!string.IsNullOrEmpty(defId) && id == defId);
      list.Add(id + "|" + name + "|" + (act ? "1" : "0"));
    }
    return string.Join("\n", list);
  }
}
'@
Add-Type -TypeDefinition $code -Language CSharp -ErrorAction SilentlyContinue
[AudioDevList]::List()
"#;
        if let Ok(out) = Command::new("powershell")
            .args(["-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", ps])
            .creation_flags(0x08000000)
            .output()
        {
            let mut devs = Vec::new();
            for line in String::from_utf8_lossy(&out.stdout).lines() {
                let p: Vec<&str> = line.trim().splitn(3, '|').collect();
                if p.len() == 3 && !p[1].is_empty() {
                    let active = p[2] == "1";
                    devs.push(AudioOutputDevice {
                        id: p[0].to_string(),
                        name: p[1].to_string(),
                        active,
                        status: if active { "Default Output".into() } else { "Ready".into() },
                    });
                }
            }
            devs.sort_by(|a, b| b.active.cmp(&a.active));
            return devs;
        }
    }
    vec![]
}

#[tauri::command]
async fn set_audio_output_device(id: String) -> bool {
    #[cfg(windows)]
    {
        if id.is_empty() { return false; }
        use std::os::windows::process::CommandExt;
        let esc = id.replace("'", "''");
        let ps = format!(r#"
$code = @'
using System;
using System.Runtime.InteropServices;
[ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")] class PolicyConfigClient {{}}
[Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPolicyConfig {{
  int f0(); int f1(); int f2(); int f3(); int f4(); int f5(); int f6(); int f7(); int f8(); int f9();
  [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string wszDeviceId, int eRole);
}}
public class AudioSwitch {{
  public static int Switch(string devId) {{
    var pc = (IPolicyConfig)(new PolicyConfigClient());
    int r0 = pc.SetDefaultEndpoint(devId, 0);
    pc.SetDefaultEndpoint(devId, 1);
    pc.SetDefaultEndpoint(devId, 2);
    return r0;
  }}
}}
'@
Add-Type -TypeDefinition $code -Language CSharp -ErrorAction SilentlyContinue
Write-Output ([AudioSwitch]::Switch('{esc}'))
"#, esc = esc);
        if let Ok(out) = Command::new("powershell")
            .args(["-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", &ps])
            .creation_flags(0x08000000)
            .output()
        {
            return String::from_utf8_lossy(&out.stdout).trim() == "0";
        }
    }
    false
}

#[tauri::command]
async fn apply_mode_preset(app: AppHandle, state: State<'_, AppState>, mode: String) -> Result<(), String> {
    let presets: Vec<(&str, f64, f64)> = match mode.as_str() {
        "creator" => vec![
            ("live-dashboard", 32.0, 56.0),
            ("now-playing", 32.0, 212.0),
            ("sticky-note", 32.0, 344.0),
            ("midnight-clock", 368.0, 56.0),
        ],
        "gaming" => vec![
            ("vitals", 32.0, 56.0),
            ("midnight-clock", 338.0, 56.0),
        ],
        "focus" => vec![
            ("pomodoro", 32.0, 56.0),
            ("midnight-clock", 288.0, 56.0),
            ("mini-calendar", 32.0, 266.0),
            ("sticky-note", 298.0, 266.0),
        ],
        "zen" => vec![],
        _ => vec![ // standard (video default!)
            ("live-dashboard", 32.0, 56.0),
            ("crypto-ticker", 32.0, 214.0),
            ("midnight-clock", 198.0, 214.0),
        ],
    };

    let (old_ids, locked, new_placements, clone) = {
        let mut cfg = state.config.lock().unwrap();
        let old_ids: Vec<String> = cfg.active_widgets.iter().map(|w| w.id.clone()).collect();
        let new_placements: Vec<WidgetPlacement> = presets
            .iter()
            .map(|(id, left, top)| {
                let (w, h) = widget_default_size(id);
                WidgetPlacement {
                    id: (*id).to_string(),
                    left: *left,
                    top: *top,
                    width: w,
                    height: h,
                    scale: 1.0,
                }
            })
            .collect();
        cfg.active_mode = mode.clone();
        cfg.taskbar_dnd = mode == "focus" || mode == "gaming";
        cfg.active_widgets = new_placements.clone();
        cfg.save();
        (old_ids, cfg.widgets_locked, new_placements, cfg.clone())
    };

    for oid in old_ids {
        if let Some(w) = app.get_webview_window(&format!("widget-{}", oid)) {
            let _ = w.close();
        }
    }
    for pl in &new_placements {
        spawn_widget_window(&app, pl, locked);
    }

    if mode == "gaming" {
        let _ = set_power_mode("perf".into()).await;
    } else if mode == "zen" {
        let _ = set_power_mode("saver".into()).await;
    } else {
        let _ = set_power_mode("balanced".into()).await;
    }

    let _ = app.emit("config-changed", &clone);
    Ok(())
}


#[tauri::command]
fn run_system_tool(tool: String) {
    #[cfg(windows)]
    {
        let target = match tool.as_str() {
            "taskmgr" => "taskmgr.exe",
            "terminal" => "wt.exe",
            "explorer" => "explorer.exe",
            "devmgmt" => "devmgmt.msc",
            "diskmgmt" => "diskmgmt.msc",
            "eventvwr" => "eventvwr.msc",
            "compmgmt" => "compmgmt.msc",
            "ncpa" => "ncpa.cpl",
            "run" => "explorer.exe shell:::{2559a1f3-21d7-11d4-bdaf-00c04f60b9f0}",
            "settings" => "ms-settings:",
            "apps" => "ms-settings:appsfeatures",
            "power" => "ms-settings:powersleep",
            "system" => "ms-settings:about",
            "magnifier" => "magnify.exe",
            "narrator" => "narrator.exe",
            "nightlight" => "ms-settings:nightlight",
            "vpn" => "ms-settings:network-vpn",
            "hotspot" => "ms-settings:network-mobilehotspot",
            "airplane" => "ms-settings:network-airplanemode",
            "sound" => "ms-settings:sound",
            "mixer" => "ms-settings:apps-volume",
            _ => return,
        };
        let _ = Command::new("cmd").args(["/C", "start", "", target]).spawn();
    }
}

#[tauri::command]
fn power_action(action: String) {
    #[cfg(windows)]
    {
        match action.as_str() {
            "lock" => { let _ = Command::new("rundll32.exe").args(["user32.dll,LockWorkStation"]).spawn(); }
            "sleep" => { let _ = Command::new("rundll32.exe").args(["powrprof.dll,SetSuspendState", "0,1,0"]).spawn(); }
            "signout" => { let _ = Command::new("shutdown").args(["/l"]).spawn(); }
            "restart" => { let _ = Command::new("shutdown").args(["/r", "/t", "0"]).spawn(); }
            "shutdown" => { let _ = Command::new("shutdown").args(["/s", "/t", "0"]).spawn(); }
            _ => {}
        }
    }
}

#[tauri::command]
fn launch_new_instance(exe: String) {
    #[cfg(windows)]
    if !exe.is_empty() {
        let _ = Command::new("cmd").args(["/C", "start", "", &exe]).spawn();
    }
}

#[tauri::command]
fn open_ms_settings(uri: String) {
    #[cfg(windows)]
    {
        let _ = Command::new("cmd").args(["/C", "start", "", &uri]).spawn();
    }
}

#[tauri::command]
fn get_dock_apps(state: State<AppState>) -> DockPayload {
    let cfg = state.config.lock().unwrap().clone();
    let all_running = win32::list_running_apps();

    let mut pinned = Vec::new();
    let mut pinned_lower = std::collections::HashSet::new();

    let mut merged_pins: Vec<(String, String, String)> = Vec::new();
    if cfg.sync_windows_pinned {
        for p in state.win_pinned.lock().unwrap().iter() {
            let low = p.0.to_lowercase();
            if cfg.hidden_win_pins.iter().any(|h| h == &low) {
                continue;
            }
            if !merged_pins.iter().any(|x| x.0.eq_ignore_ascii_case(&p.0)) {
                merged_pins.push(p.clone());
            }
        }
    }
    for p in &cfg.pinned_app_paths {
        if !merged_pins.iter().any(|x| x.0.eq_ignore_ascii_case(p)) {
            let name = Path::new(p).file_stem().and_then(|s| s.to_str()).unwrap_or("App").to_string();
            merged_pins.push((p.clone(), name, p.clone()));
        }
    }

    for (exe, disp_name, ico_src) in &merged_pins {
        let key = exe.to_lowercase();
        pinned_lower.insert(key.clone());
        if let Some(r) = all_running.iter().find(|a| a.exe.to_lowercase() == key || a.title.to_lowercase().contains(&disp_name.to_lowercase())) {
            let mut item = r.clone();
            item.pinned = true;
            pinned.push(item);
        } else {
            let mut icon = win32::extract_exe_icon_data_uri(ico_src);
            if icon.is_empty() { icon = win32::extract_exe_icon_data_uri(exe); }
            pinned.push(RunningApp {
                hwnd: 0,
                pid: 0,
                title: disp_name.clone(),
                exe: exe.clone(),
                icon,
                active: false,
                running: false,
                pinned: true,
                windows: vec![],
            });
        }
    }

    let win_pins_snap = state.win_pinned.lock().unwrap().clone();
    let running: Vec<RunningApp> = all_running
        .into_iter()
        .filter(|a| !pinned_lower.contains(&a.exe.to_lowercase()))
        .map(|mut a| {
            if a.icon.is_empty() {
                let tl = a.title.to_lowercase();
                if let Some((_, _, ico_src)) = win_pins_snap.iter().find(|(_, nm, _)| {
                    let nl = nm.to_lowercase();
                    !nl.is_empty() && (tl.contains(&nl) || nl.contains(&tl))
                }) {
                    a.icon = win32::extract_exe_icon_data_uri(ico_src);
                }
            }
            a
        })
        .take(14)
        .collect();

    DockPayload { pinned, running }
}

#[tauri::command]
fn focus_or_launch_app(hwnd: i64, exe: String) {
    if hwnd != 0 {
        win32::toggle_focus_window(hwnd);
    } else if !exe.is_empty() {
        #[cfg(windows)]
        {
            if exe.starts_with("shell:") {
                let _ = Command::new("explorer.exe").arg(&exe).spawn();
            } else {
                let _ = Command::new("cmd").args(["/C", "start", "", &exe]).spawn();
            }
        }
    }
}

#[tauri::command]
fn minimize_app(hwnd: i64) {
    win32::minimize_window(hwnd);
}

#[tauri::command]
fn close_app(hwnd: i64) {
    win32::close_window(hwnd);
}

#[tauri::command]
fn toggle_pin_app(app: AppHandle, state: State<AppState>, exe: String) {
    if exe.is_empty() {
        return;
    }
    let lower = exe.to_lowercase();
    let is_win_pin = state.win_pinned.lock().unwrap().iter().any(|p| p.0.to_lowercase() == lower);
    let mut cfg = state.config.lock().unwrap();
    let in_custom = cfg.pinned_app_paths.iter().any(|p| p.to_lowercase() == lower);
    let is_hidden_win = cfg.hidden_win_pins.iter().any(|h| h == &lower);

    if in_custom || (is_win_pin && !is_hidden_win) {
        // Unpin!
        cfg.pinned_app_paths.retain(|p| p.to_lowercase() != lower);
        if is_win_pin && !is_hidden_win {
            cfg.hidden_win_pins.push(lower);
        }
    } else {
        // Pin!
        cfg.hidden_win_pins.retain(|h| h != &lower);
        if !is_win_pin {
            cfg.pinned_app_paths.push(exe);
        }
    }
    cfg.save();
    let clone = cfg.clone();
    drop(cfg);
    let _ = app.emit("config-changed", &clone);
}

#[tauri::command]
fn trigger_win_task_view() {
    win32::send_win_key(Some(0x09)); // Win+Tab
}

#[tauri::command]
fn paste_clipboard_text(text: String) {
    if let Ok(mut cb) = arboard::Clipboard::new() {
        let _ = cb.set_text(text);
    }
    std::thread::spawn(|| {
        win32::paste_into_last_window();
    });
}

#[tauri::command]
fn copy_files_to_clipboard(paths: Vec<String>) {
    if paths.is_empty() { return; }
    #[cfg(windows)]
    {
        use std::os::windows::process::CommandExt;
        let quoted: Vec<String> = paths.iter().map(|p| format!("'{}'", p.replace("'", "''"))).collect();
        let ps = format!("Set-Clipboard -Path @({})", quoted.join(","));
        let _ = Command::new("powershell")
            .args(["-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", &ps])
            .creation_flags(0x08000000)
            .spawn();
    }
}

#[tauri::command]
async fn browse_shelf_files() -> Vec<String> {
    #[cfg(windows)]
    {
        use std::os::windows::process::CommandExt;
        let ps = r#"
Add-Type -AssemblyName System.Windows.Forms
$d = New-Object System.Windows.Forms.OpenFileDialog
$d.Multiselect = $true
$d.Title = 'Add files to AetherNotch Shelf'
if ($d.ShowDialog() -eq 'OK') { $d.FileNames | ForEach-Object { Write-Output $_ } }
"#;
        if let Ok(out) = Command::new("powershell")
            .args(["-NoProfile", "-STA", "-WindowStyle", "Hidden", "-Command", ps])
            .creation_flags(0x08000000)
            .output()
        {
            return String::from_utf8_lossy(&out.stdout).lines().map(|s| s.trim().to_string()).filter(|s| !s.is_empty()).collect();
        }
    }
    vec![]
}

#[tauri::command]
fn copy_to_clipboard(text: String) {
    if let Ok(mut cb) = arboard::Clipboard::new() {
        let _ = cb.set_text(text);
    }
}

#[tauri::command]
fn toggle_coffee(state: State<AppState>) -> bool {
    let mut guard = state.coffee_on.lock().unwrap();
    *guard = !*guard;
    win32::set_coffee_mode(*guard);
    *guard
}

#[tauri::command]
fn load_notes() -> String {
    fs::read_to_string(AppConfig::notes_path()).unwrap_or_default()
}

#[tauri::command]
fn save_notes(text: String) {
    let path = AppConfig::notes_path();
    if let Some(p) = path.parent() {
        let _ = fs::create_dir_all(p);
    }
    let _ = fs::write(path, text);
}


#[cfg(windows)]
fn read_windows_pinned_exes() -> Vec<(String, String, String)> {
    use std::os::windows::process::CommandExt;
    const CREATE_NO_WINDOW: u32 = 0x08000000;
    let ps = r#"
$seen = @{}
$dir = Join-Path $env:APPDATA 'Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar'
$sh = New-Object -ComObject WScript.Shell
if (Test-Path $dir) {
  Get-ChildItem -Path $dir -Filter '*.lnk' -ErrorAction SilentlyContinue | ForEach-Object {
    try {
      $sc = $sh.CreateShortcut($_.FullName)
      $t = if ($sc.TargetPath -and (Test-Path $sc.TargetPath)) { $sc.TargetPath } else { $_.FullName }
      $ico = ($sc.IconLocation -split ',')[0]
      if (-not $ico -or -not (Test-Path $ico)) { $ico = $t }
      $key = $_.BaseName.ToLower()
      if (-not $seen.ContainsKey($key)) {
        $seen[$key] = $true
        Write-Output ($t + '|' + $_.BaseName + '|' + $ico)
      }
    } catch {}
  }
}
try {
  $fav = (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Taskband' -ErrorAction SilentlyContinue).Favorites
  if ($fav) {
    $utf16 = [System.Text.Encoding]::Unicode.GetString($fav)
    $utf16Low = $utf16.ToLower()
    if ($utf16Low.Contains('explorer') -and -not $seen.ContainsKey('file explorer')) {
      $seen['file explorer'] = $true
      Write-Output ('C:\Windows\explorer.exe|File Explorer|C:\Windows\explorer.exe')
    }
    $pkgMap = @{}
    Get-AppxPackage -ErrorAction SilentlyContinue | ForEach-Object {
      if ($_.PackageFamilyName -and $_.InstallLocation) {
        $pkgMap[$_.PackageFamilyName.ToLower()] = $_.InstallLocation
      }
    }
    Get-StartApps | ForEach-Object {
      $id = $_.AppID.Trim()
      $nm = $_.Name.Trim()
      if ($id -and $nm -and $id.Contains('!') -and $utf16Low.Contains($id.ToLower())) {
        $k = $nm.ToLower()
        if (-not $seen.ContainsKey($k)) {
          $seen[$k] = $true
          $icoPath = ''
          try {
            $fam = ($id -split '!')[0].ToLower()
            $loc = $pkgMap[$fam]
            if ($loc -and (Test-Path $loc)) {
              $man = Join-Path $loc 'AppxManifest.xml'
              $relLogo = ''
              if (Test-Path $man) {
                $xml = Get-Content $man -Raw -ErrorAction SilentlyContinue
                if ($xml -match 'Square44x44Logo="([^"]+)"') { $relLogo = $Matches[1] }
                elseif ($xml -match '<Logo>([^<]+)</Logo>') { $relLogo = $Matches[1] }
              }
              if ($relLogo) {
                $cand = Join-Path $loc $relLogo
                if (Test-Path $cand) { $icoPath = $cand }
                else {
                  $dirL = Split-Path $cand -Parent
                  $stemL = [System.IO.Path]::GetFileNameWithoutExtension($cand)
                  if (Test-Path $dirL) {
                    $best = Get-ChildItem -Path $dirL -Filter ($stemL + '*.png') -ErrorAction SilentlyContinue | Sort-Object Length -Descending | Select-Object -First 1
                    if ($best) { $icoPath = $best.FullName }
                  }
                }
              }
              if (-not $icoPath) {
                $assetsDir = Join-Path $loc 'Assets'
                if (Test-Path $assetsDir) {
                  $best = Get-ChildItem -Path $assetsDir -Filter '*Logo*.png' -ErrorAction SilentlyContinue | Sort-Object Length -Descending | Select-Object -First 1
                  if ($best) { $icoPath = $best.FullName }
                }
              }
            }
          } catch {}
          Write-Output ('shell:AppsFolder\' + $id + '|' + $nm + '|' + $icoPath)
        }
      }
    }
  }
} catch {}
"#;
    let mut out_list: Vec<(String, String, String)> = Vec::new();
    if let Ok(out) = Command::new("powershell")
        .args(["-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", ps])
        .creation_flags(CREATE_NO_WINDOW)
        .output()
    {
        for line in String::from_utf8_lossy(&out.stdout).lines() {
            let parts: Vec<&str> = line.trim().splitn(3, '|').collect();
            if parts.len() == 3 && !parts[0].is_empty() {
                if !out_list.iter().any(|x| x.0.eq_ignore_ascii_case(parts[0])) {
                    out_list.push((parts[0].to_string(), parts[1].to_string(), parts[2].to_string()));
                }
            }
        }
    }
    out_list
}

#[cfg(not(windows))]
fn read_windows_pinned_exes() -> Vec<(String, String, String)> { vec![] }

fn widget_default_size(id: &str) -> (f64, f64) {
    match id {
        "live-dashboard" => (320.0, 142.0),
        "crypto-ticker" => (154.0, 152.0),
        "midnight-clock" => (154.0, 152.0),
        "monolith" => (240.0, 175.0),
        "weekday-script" => (300.0, 150.0),
        "neo-tokyo" => (260.0, 130.0),
        "greeting" => (290.0, 125.0),
        "vitals" => (290.0, 130.0),
        "year-progress" => (270.0, 110.0),
        "weather" => (250.0, 140.0),
        "now-playing" => (310.0, 118.0),
        "mini-calendar" => (250.0, 235.0),
        "pomodoro" => (240.0, 195.0),
        "sticky-note" => (260.0, 190.0),
        "analog-clock" => (190.0, 190.0),
        "quote" => (300.0, 130.0),
        _ => (260.0, 150.0),
    }
}

fn spawn_widget_window(app: &AppHandle, pl: &WidgetPlacement, locked: bool) {
    let label = format!("widget-{}", pl.id);
    if app.get_webview_window(&label).is_some() {
        return;
    }
    let url = WebviewUrl::App(format!("widget.html?id={}", pl.id).into());
    let sc = pl.scale.clamp(0.65, 1.8);
    if let Ok(win) = WebviewWindowBuilder::new(app, &label, url)
        .title("")
        .inner_size((pl.width * sc).round(), (pl.height * sc).round())
        .position(pl.left, pl.top)
        .decorations(false)
        .transparent(true)
        .shadow(false)
        .skip_taskbar(true)
        .resizable(false)
        .build()
    {
        let _ = win.set_ignore_cursor_events(locked);
        #[cfg(windows)]
        if let Ok(hwnd) = win.hwnd() {
            let pin = app.state::<AppState>().config.lock().unwrap().widgets_pin_to_desktop;
            if pin {
                win32::pin_window_to_desktop(hwnd.0 as isize as i64, true);
            }
        }
    }
}

#[tauri::command]
async fn toggle_widget(app: AppHandle, state: State<'_, AppState>, id: String) -> Result<(), String> {
    let label = format!("widget-{}", id);
    if let Some(win) = app.get_webview_window(&label) {
        let _ = win.close();
        let clone = {
            let mut cfg = state.config.lock().unwrap();
            cfg.active_widgets.retain(|w| w.id != id);
            cfg.save();
            cfg.clone()
        };
        let _ = app.emit("config-changed", &clone);
        return Ok(());
    }

    let (pl, locked, clone) = {
        let mut cfg = state.config.lock().unwrap();
        let (w, h) = widget_default_size(&id);
        let idx = cfg.active_widgets.len();
        let pl = WidgetPlacement {
            id: id.clone(),
            left: 54.0 + ((idx % 3) as f64) * 300.0,
            top: 86.0 + ((idx / 3) as f64) * 195.0,
            width: w,
            height: h,
            scale: 1.0,
        };
        let locked = cfg.widgets_locked;
        cfg.active_widgets.push(pl.clone());
        cfg.save();
        (pl, locked, cfg.clone())
    };
    // Lock is dropped BEFORE building the WebView2 window (prevents STA deadlock!)
    spawn_widget_window(&app, &pl, locked);
    let _ = app.emit("config-changed", &clone);
    Ok(())
}

#[tauri::command]
fn set_taskbar_height(tb: tauri::WebviewWindow, state: State<AppState>, height: f64) {
    let (edge, inset) = {
        let c = state.config.lock().unwrap_or_else(|e| e.into_inner());
        (c.taskbar_edge.clone(), top_bar_inset(&c))
    };
    if let Ok(Some(mon)) = tb.current_monitor() {
        let scale = mon.scale_factor();
        let mx = mon.position().x as f64 / scale;
        let my = mon.position().y as f64 / scale;
        let sw = mon.size().width as f64 / scale;
        let sh = mon.size().height as f64 / scale;
        match edge.as_str() {
            "left" => {
                let w = if height > 120.0 { 420.0 } else { 84.0 };
                let _ = tb.set_size(LogicalSize::new(w, (sh - inset - 16.0).max(400.0)));
                let _ = tb.set_position(LogicalPosition::new(mx, my + inset + 8.0));
            }
            "right" => {
                let w = if height > 120.0 { 420.0 } else { 84.0 };
                let _ = tb.set_size(LogicalSize::new(w, (sh - inset - 16.0).max(400.0)));
                let _ = tb.set_position(LogicalPosition::new(mx + (sw - w).max(0.0), my + inset + 8.0));
            }
            "top" => {
                let _ = tb.set_size(LogicalSize::new((sw - 16.0).max(600.0), height));
                let _ = tb.set_position(LogicalPosition::new(mx + 8.0, my + inset));
            }
            _ => {
                let _ = tb.set_size(LogicalSize::new((sw - 16.0).max(600.0), height));
                let _ = tb.set_position(LogicalPosition::new(mx + 8.0, my + (sh - height).max(0.0)));
            }
        }
    }
}

#[tauri::command]
fn trigger_win_emoji() {
    win32::send_win_key(Some(0xBE)); // Win + . (Emoji & more)
}

#[tauri::command]
fn open_touch_keyboard() {
    #[cfg(windows)]
    { let _ = Command::new("cmd").args(["/C", "start", "", "tabtip.exe"]).spawn(); }
}


#[tauri::command]
fn resize_widget(app: AppHandle, state: State<AppState>, id: String, scale: f64) {
    let sc = scale.clamp(0.65, 1.8);
    let (new_w, new_h, clone) = {
        let mut cfg = state.config.lock().unwrap();
        let mut sz = (260.0, 150.0);
        if let Some(pl) = cfg.active_widgets.iter_mut().find(|w| w.id == id) {
            pl.scale = sc;
            sz = ((pl.width * sc).round(), (pl.height * sc).round());
        }
        cfg.save();
        (sz.0, sz.1, cfg.clone())
    };
    if let Some(win) = app.get_webview_window(&format!("widget-{}", id)) {
        let _ = win.set_size(LogicalSize::new(new_w, new_h));
    }
    let _ = app.emit("config-changed", &clone);
}

#[derive(Debug, Clone, Serialize)]
#[serde(rename_all = "camelCase")]
struct UpdateInfo {
    has_update: bool,
    current_version: String,
    latest_version: String,
    download_url: String,
    release_notes: String,
}

fn is_newer_version(latest: &str, current: &str) -> bool {
    let parse = |s: &str| -> Vec<u64> {
        s.trim_start_matches('v')
            .split(['-', '+'])
            .next()
            .unwrap_or("")
            .split('.')
            .map(|p| p.parse::<u64>().unwrap_or(0))
            .collect()
    };
    let a = parse(latest);
    let b = parse(current);
    let len = a.len().max(b.len());
    for i in 0..len {
        let av = *a.get(i).unwrap_or(&0);
        let bv = *b.get(i).unwrap_or(&0);
        if av != bv {
            return av > bv;
        }
    }
    false
}

#[tauri::command]
async fn check_for_update() -> UpdateInfo {
    let cur = env!("CARGO_PKG_VERSION").to_string();
    #[cfg(windows)]
    {
        use std::os::windows::process::CommandExt;
        let ps = r#"
try {
  $r = Invoke-RestMethod -Uri 'https://api.github.com/repos/Devansh171021/AetherNotch/releases/latest' -Headers @{ 'User-Agent' = 'AetherNotch' } -TimeoutSec 8
  $tag = ($r.tag_name -replace '^v','')
  $asset = $r.assets | Where-Object { $_.name -like '*-setup.exe' } | Select-Object -First 1
  $url = if ($asset) { $asset.browser_download_url } else { $r.html_url }
  $notes = ($r.body -replace '[\r\n]+',' ')
  if ($notes.Length -gt 140) { $notes = $notes.Substring(0, 140) + '...' }
  Write-Output ("OK|" + $tag + "|" + $url + "|" + $notes)
} catch { Write-Output 'ERR' }
"#;
        if let Ok(out) = Command::new("powershell")
            .args(["-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", ps])
            .creation_flags(0x08000000)
            .output()
        {
            let txt = String::from_utf8_lossy(&out.stdout).trim().to_string();
            if let Some(rest) = txt.strip_prefix("OK|") {
                let p: Vec<&str> = rest.splitn(3, '|').collect();
                if p.len() == 3 && !p[0].is_empty() {
                    let latest = p[0].trim().to_string();
                    let has_update = is_newer_version(&latest, &cur);
                    return UpdateInfo {
                        has_update,
                        current_version: cur,
                        latest_version: latest,
                        download_url: p[1].trim().to_string(),
                        release_notes: p[2].trim().to_string(),
                    };
                }
            }
        }
    }
    UpdateInfo {
        has_update: false,
        current_version: cur.clone(),
        latest_version: cur,
        download_url: String::new(),
        release_notes: String::new(),
    }
}

#[tauri::command]
async fn download_and_install_update(app: AppHandle, url: String) -> Result<String, String> {
    let trimmed = url.trim();
    if trimmed.is_empty() {
        return Err("No installer URL".into());
    }
    let allowed = trimmed.starts_with("https://github.com/Devansh171021/AetherNotch/releases/download/")
        || trimmed.starts_with("https://objects.githubusercontent.com/");
    if !allowed || !trimmed.to_ascii_lowercase().ends_with("-setup.exe") {
        return Err("Blocked untrusted update URL".into());
    }
    #[cfg(windows)]
    {
        use std::os::windows::process::CommandExt;
        let esc_url = trimmed.replace('\'', "''");
        let ps = format!(
            "$ErrorActionPreference = 'Stop'; $dst = Join-Path $env:TEMP 'AetherNotch-update-setup.exe'; Invoke-WebRequest -Uri '{}' -OutFile $dst -UseBasicParsing; if (-not (Test-Path $dst) -or (Get-Item $dst).Length -lt 100000) {{ throw 'Downloaded installer invalid' }}; Start-Process -FilePath $dst",
            esc_url
        );
        let status = Command::new("powershell")
            .args(["-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", &ps])
            .creation_flags(0x08000000)
            .status();
        match status {
            Ok(s) if s.success() => {
                win32::set_native_taskbar_visible(true);
                win32::set_coffee_mode(false);
                app.exit(0);
                return Ok("Launching installer".into());
            }
            _ => return Err("Update download failed".into()),
        }
    }
    #[allow(unreachable_code)]
    Err("Update download failed".into())
}

#[tauri::command]
fn toggle_plugin(app: AppHandle, state: State<AppState>, id: String) {
    let clone = {
        let mut cfg = state.config.lock().unwrap();
        if cfg.installed_plugins.contains(&id) {
            cfg.installed_plugins.retain(|x| x != &id);
        } else {
            cfg.installed_plugins.push(id);
        }
        cfg.save();
        cfg.clone()
    };
    let _ = app.emit("config-changed", &clone);
}

#[tauri::command]
fn export_settings(state: State<AppState>) -> String {
    let cfg = state.config.lock().unwrap().clone();
    let mut dst = dirs::desktop_dir().unwrap_or_else(|| std::path::PathBuf::from("."));
    dst.push("AetherNotch-backup.json");
    if let Ok(json) = serde_json::to_string_pretty(&cfg) {
        if fs::write(&dst, json).is_ok() {
            return dst.to_string_lossy().to_string();
        }
    }
    String::new()
}

#[tauri::command]
async fn import_settings(app: AppHandle, state: State<'_, AppState>) -> Result<bool, String> {
    #[cfg(windows)]
    {
        use std::os::windows::process::CommandExt;
        let ps = r#"
Add-Type -AssemblyName System.Windows.Forms
$d = New-Object System.Windows.Forms.OpenFileDialog
$d.Filter = 'AetherNotch Backup (*.json)|*.json'
$d.Title = 'Import AetherNotch Settings'
if ($d.ShowDialog() -eq 'OK') { Write-Output $d.FileName }
"#;
        if let Ok(out) = Command::new("powershell")
            .args(["-NoProfile", "-STA", "-WindowStyle", "Hidden", "-Command", ps])
            .creation_flags(0x08000000)
            .output()
        {
            let p = String::from_utf8_lossy(&out.stdout).trim().to_string();
            if !p.is_empty() {
                if let Ok(raw) = fs::read_to_string(&p) {
                    if let Ok(parsed) = serde_json::from_str::<AppConfig>(&raw) {
                        save_config(app, state, parsed);
                        return Ok(true);
                    }
                }
            }
        }
    }
    Ok(false)
}

#[tauri::command]
fn save_widget_pos(state: State<AppState>, id: String, left: f64, top: f64) {
    let mut cfg = state.config.lock().unwrap();
    if let Some(pl) = cfg.active_widgets.iter_mut().find(|w| w.id == id) {
        pl.left = left;
        pl.top = top;
        cfg.save();
    }
}

#[tauri::command]
fn open_path(path: String) {
    #[cfg(windows)]
    {
        if path.starts_with("shell:") {
            let _ = Command::new("explorer.exe").arg(&path).spawn();
        } else {
            let _ = Command::new("cmd").args(["/C", "start", "", &path]).spawn();
        }
    }
}

#[tauri::command]
fn search_everything(state: State<AppState>, query: String, filter: String, limit: Option<usize>) -> indexer::SearchResponse {
    state.indexer.search(&query, &filter, limit.unwrap_or(45))
}

#[tauri::command]
fn trigger_reindex(state: State<AppState>) {
    state.indexer.start_reindex();
}


#[tauri::command]
fn open_settings_tab(app: AppHandle, tab: String) {
    if let Some(win) = app.get_webview_window("settings") {
        let _ = win.show();
        let _ = win.unminimize();
        let _ = win.set_focus();
        let _ = app.emit("settings-tab", tab);
    }
}

#[tauri::command]
async fn get_window_preview(hwnd: i64) -> String {
    win32::capture_window_thumbnail(hwnd)
}

#[tauri::command]
fn run_as_admin(exe: String) {
    #[cfg(windows)]
    if !exe.is_empty() {
        use std::os::windows::process::CommandExt;
        let escaped = exe.replace("'", "''");
        let ps = format!("Start-Process -FilePath '{}' -Verb RunAs", escaped);
        let _ = Command::new("powershell")
            .args(["-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", &ps])
            .creation_flags(0x08000000)
            .spawn();
    }
}

#[tauri::command]
fn close_all_windows(hwnds: Vec<i64>) {
    for h in hwnds {
        win32::close_window(h);
    }
}

#[tauri::command]
fn reorder_pinned_apps(app: AppHandle, state: State<AppState>, paths: Vec<String>) {
    let clone = {
        let mut cfg = state.config.lock().unwrap();
        cfg.pinned_app_paths = paths;
        cfg.save();
        cfg.clone()
    };
    let _ = app.emit("config-changed", &clone);
}

#[tauri::command]
fn search_web(query: String) {
    #[cfg(windows)]
    {
        let q = query.trim();
        if q.is_empty() { return; }
        let mut enc = String::new();
        for b in q.bytes() {
            match b {
                b'A'..=b'Z' | b'a'..=b'z' | b'0'..=b'9' | b'-' | b'_' | b'.' => enc.push(b as char),
                b' ' => enc.push('+'),
                _ => enc.push_str(&format!("%{:02X}", b)),
            }
        }
        let url = format!("https://www.google.com/search?q={}", enc);
        let _ = Command::new("cmd").args(["/C", "start", "", &url]).spawn();
    }
}

#[cfg(windows)]
fn query_quick_status_sync() -> QuickStatus {
    use std::os::windows::process::CommandExt;
    let ps = r#"
$vol = 65; $mut = 0; $bri = -1; $ssid = ''; $net = 'offline'; $mic = 0; $cam = 0; $pm = 'balanced'
try {
  $code = @'
using System;
using System.Runtime.InteropServices;
public class MasterVolQ {
  [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator {}
  [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IMMDeviceEnumerator { int NotImpl1(); [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppDevice); }
  [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IMMDevice { [PreserveSig] int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface); }
  [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IAudioEndpointVolume {
    int f0(); int f1(); int f2(); int f3(); int f4(); int f5();
    [PreserveSig] int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);
    int f7();
    [PreserveSig] int GetMasterVolumeLevelScalar(out float pfLevel);
    int f9(); int f10(); int f11();
    [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid pguidEventContext);
    [PreserveSig] int GetMute(out bool pbMute);
  }
  public static string Read() {
    var en = (IMMDeviceEnumerator)(new MMDeviceEnumerator());
    IMMDevice dev; en.GetDefaultAudioEndpoint(0, 1, out dev);
    Guid iid = typeof(IAudioEndpointVolume).GUID;
    object o; dev.Activate(ref iid, 23, IntPtr.Zero, out o);
    var v = (IAudioEndpointVolume)o;
    float lv; bool mu; v.GetMasterVolumeLevelScalar(out lv); v.GetMute(out mu);
    return ((int)Math.Round(lv * 100)) + "|" + (mu ? "1" : "0");
  }
}
'@
  Add-Type -TypeDefinition $code -Language CSharp -ErrorAction SilentlyContinue
  $vr = [MasterVolQ]::Read().Split('|')
  $vol = [int]$vr[0]; $mut = [int]$vr[1]
} catch {}
try {
  $b = Get-CimInstance -Namespace root/WMI -ClassName WmiMonitorBrightness -ErrorAction SilentlyContinue | Select-Object -First 1
  if ($b) { $bri = [int]$b.CurrentBrightness }
} catch {}
try {
  $w = netsh wlan show interfaces 2>$null | Select-String '^\s*SSID\s*:\s*(.+)$'
  if ($w) { $ssid = $w.Matches[0].Groups[1].Value.Trim(); $net = 'wifi' }
  else {
    $eth = Get-NetAdapter -Physical -ErrorAction SilentlyContinue | Where-Object { $_.Status -eq 'Up' } | Select-Object -First 1
    if ($eth) { $net = 'ethernet'; $ssid = $eth.Name }
  }
} catch {}
try {
  $m = Get-ChildItem 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone' -Recurse -ErrorAction SilentlyContinue | Get-ItemProperty -ErrorAction SilentlyContinue | Where-Object { $_.LastUsedTimeStart -gt 0 -and $_.LastUsedTimeStop -eq 0 } | Select-Object -First 1
  if ($m) { $mic = 1 }
  $c = Get-ChildItem 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\webcam' -Recurse -ErrorAction SilentlyContinue | Get-ItemProperty -ErrorAction SilentlyContinue | Where-Object { $_.LastUsedTimeStart -gt 0 -and $_.LastUsedTimeStop -eq 0 } | Select-Object -First 1
  if ($c) { $cam = 1 }
} catch {}
Write-Output "$vol|$mut|$bri|$ssid|$net|$mic|$cam|$pm"
"#;
    if let Ok(out) = Command::new("powershell")
        .args(["-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", ps])
        .creation_flags(0x08000000)
        .output()
    {
        let line = String::from_utf8_lossy(&out.stdout).lines().last().unwrap_or("").trim().to_string();
        let p: Vec<&str> = line.splitn(8, '|').collect();
        if p.len() == 8 {
            return QuickStatus {
                master_volume: p[0].parse().unwrap_or(65),
                muted: p[1] == "1",
                brightness: p[2].parse().unwrap_or(-1),
                wifi_ssid: p[3].to_string(),
                net_type: p[4].to_string(),
                mic_active: p[5] == "1",
                cam_active: p[6] == "1",
                power_mode: p[7].to_string(),
            };
        }
    }
    QuickStatus::default()
}

#[cfg(not(windows))]
fn query_quick_status_sync() -> QuickStatus { QuickStatus::default() }

#[tauri::command]
async fn get_quick_status(state: State<'_, AppState>) -> Result<QuickStatus, String> {
    let qs = query_quick_status_sync();
    *state.quick.lock().unwrap() = qs.clone();
    Ok(qs)
}

#[tauri::command]
async fn set_master_volume(volume: u32, mute: Option<bool>) {
    #[cfg(windows)]
    {
        use std::os::windows::process::CommandExt;
        let lvl = (volume.min(100) as f32) / 100.0;
        let mute_cmd = match mute {
            Some(true) => "[MasterVolS]::Mute($true)".to_string(),
            Some(false) => "[MasterVolS]::Mute($false)".to_string(),
            None => format!("[MasterVolS]::Set({}f)", lvl),
        };
        let ps = format!(r#"
$code = @'
using System;
using System.Runtime.InteropServices;
public class MasterVolS {{
  [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator {{}}
  [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IMMDeviceEnumerator {{ int NotImpl1(); [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppDevice); }}
  [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IMMDevice {{ [PreserveSig] int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface); }}
  [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IAudioEndpointVolume {{
    int f0(); int f1(); int f2(); int f3(); int f4(); int f5();
    [PreserveSig] int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);
    int f7(); int f8(); int f9(); int f10(); int f11();
    [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid pguidEventContext);
  }}
  static IAudioEndpointVolume Dev() {{
    var en = (IMMDeviceEnumerator)(new MMDeviceEnumerator());
    IMMDevice dev; en.GetDefaultAudioEndpoint(0, 1, out dev);
    Guid iid = typeof(IAudioEndpointVolume).GUID;
    object o; dev.Activate(ref iid, 23, IntPtr.Zero, out o);
    return (IAudioEndpointVolume)o;
  }}
  public static void Set(float f) {{ Guid g = Guid.Empty; Dev().SetMasterVolumeLevelScalar(f, ref g); }}
  public static void Mute(bool m) {{ Guid g = Guid.Empty; Dev().SetMute(m, ref g); }}
}}
'@
Add-Type -TypeDefinition $code -Language CSharp
{mute_cmd}
"#, mute_cmd=mute_cmd);
        let _ = Command::new("powershell")
            .args(["-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", &ps])
            .creation_flags(0x08000000)
            .output();
    }
}

#[tauri::command]
async fn set_brightness(level: u32) {
    #[cfg(windows)]
    {
        use std::os::windows::process::CommandExt;
        let lvl = level.min(100);
        let ps = format!("(Get-WmiObject -Namespace root/WMI -Class WmiMonitorBrightnessMethods).WmiSetBrightness(1, {})", lvl);
        let _ = Command::new("powershell")
            .args(["-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", &ps])
            .creation_flags(0x08000000)
            .output();
    }
}

#[tauri::command]
async fn set_power_mode(mode: String) {
    #[cfg(windows)]
    {
        use std::os::windows::process::CommandExt;
        let guid = match mode.as_str() {
            "saver" => "a1841308-3541-4fab-bc81-f71556f20b4a",
            "perf" => "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c",
            _ => "381b4222-f694-41f0-9685-ff5bb260df2e",
        };
        let _ = Command::new("powercfg")
            .args(["/setactive", guid])
            .creation_flags(0x08000000)
            .output();
    }
}

#[cfg(windows)]
fn scan_start_catalog() -> Vec<StartEntry> {
    use std::os::windows::process::CommandExt;
    let ps = r#"
$seen = @{}
$dirs = @(
  (Join-Path $env:ProgramData 'Microsoft\Windows\Start Menu\Programs'),
  (Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs')
)
foreach ($d in $dirs) {
  if (Test-Path $d) {
    Get-ChildItem -Path $d -Recurse -Filter '*.lnk' -ErrorAction SilentlyContinue | ForEach-Object {
      $n = $_.BaseName
      if ($n -notmatch 'Uninstall|Help|ReadMe|Website' -and -not $seen.ContainsKey($n.ToLower())) {
        $seen[$n.ToLower()] = $true
        Write-Output ("app|" + $n + "|" + $_.FullName)
      }
    }
  }
}
$rec = Join-Path $env:APPDATA 'Microsoft\Windows\Recent'
if (Test-Path $rec) {
  Get-ChildItem -Path $rec -Filter '*.lnk' -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 12 | ForEach-Object {
    Write-Output ("recent|" + $_.BaseName + "|" + $_.FullName)
  }
}
"#;
    let mut entries = Vec::new();
    if let Ok(out) = Command::new("powershell")
        .args(["-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", ps])
        .creation_flags(0x08000000)
        .output()
    {
        for line in String::from_utf8_lossy(&out.stdout).lines() {
            let p: Vec<&str> = line.trim().splitn(3, '|').collect();
            if p.len() == 3 && !p[1].is_empty() {
                entries.push(StartEntry {
                    kind: p[0].to_string(),
                    name: p[1].to_string(),
                    path: p[2].to_string(),
                });
            }
        }
    }
    entries.sort_by(|a, b| a.kind.cmp(&b.kind).then(a.name.to_lowercase().cmp(&b.name.to_lowercase())));
    entries.truncate(160);
    entries
}

#[cfg(not(windows))]
fn scan_start_catalog() -> Vec<StartEntry> { vec![] }

#[tauri::command]
fn get_start_catalog(state: State<AppState>) -> Vec<StartEntry> {
    let mut guard = state.start_catalog.lock().unwrap();
    if guard.is_empty() {
        *guard = scan_start_catalog();
    }
    guard.clone()
}


#[tauri::command]
fn get_username() -> String {
    std::env::var("USERNAME")
        .or_else(|_| std::env::var("USER"))
        .unwrap_or_else(|_| "User".into())
}

#[tauri::command]
fn open_user_folder(kind: String) {
    let dir = match kind.as_str() {
        "documents" => dirs::document_dir(),
        "downloads" => dirs::download_dir(),
        "pictures" => dirs::picture_dir(),
        "desktop" => dirs::desktop_dir(),
        _ => dirs::home_dir(),
    };
    if let Some(p) = dir {
        #[cfg(windows)]
        { let _ = Command::new("explorer.exe").arg(p).spawn(); }
    }
}

#[tauri::command]
fn open_file_location(path: String) {
    #[cfg(windows)]
    if !path.is_empty() {
        let _ = Command::new("explorer.exe").args(["/select,", &path]).spawn();
    }
}

#[tauri::command]
fn run_shell_command(cmd: String) {
    #[cfg(windows)]
    if !cmd.trim().is_empty() {
        let _ = Command::new("cmd").args(["/C", "start", "cmd", "/K", cmd.trim()]).spawn();
    }
}

#[tauri::command]
fn hide_floating_panels(app: AppHandle, state: State<AppState>) {
    for lbl in ["start", "search", "quicksettings"] {
        if let Some(w) = app.get_webview_window(lbl) {
            let _ = w.hide();
        }
    }
    let mode = state.config.lock().unwrap_or_else(|e| e.into_inner()).monitor_mode.clone();
    if let Some(mb) = app.get_webview_window("menubar") {
        position_menubar(&app, &mb, &mode, 34.0);
    }
}

#[tauri::command]
fn toggle_floating_panel(app: AppHandle, state: State<AppState>, kind: String, anchor: Option<String>) {
    let all = ["start", "search", "quicksettings"];
    let mut was_visible = false;
    if let Some(target) = app.get_webview_window(&kind) {
        was_visible = target.is_visible().unwrap_or(false);
    }
    for lbl in all {
        if let Some(w) = app.get_webview_window(lbl) {
            let _ = w.hide();
        }
    }
    let (mode, inset) = {
        let c = state.config.lock().unwrap_or_else(|e| e.into_inner());
        (c.monitor_mode.clone(), top_bar_inset(&c))
    };
    if let Some(mb) = app.get_webview_window("menubar") {
        position_menubar(&app, &mb, &mode, 34.0);
    }
    if was_visible {
        return;
    }
    if let Some(win) = app.get_webview_window(&kind) {
        if let Some(mon) = pick_notch_monitor(&app, &mode) {
            let scale = mon.scale_factor();
            let mx = mon.position().x as f64 / scale;
            let my = mon.position().y as f64 / scale;
            let sw = mon.size().width as f64 / scale;
            let sh = mon.size().height as f64 / scale;
            let is_top = anchor.as_deref() == Some("top");
            let (w_sz, h_sz, x, y) = match kind.as_str() {
                "start" => (sw, (sh - inset).max(500.0), mx, my + inset),
                "search" => (760.0, 500.0, mx + (sw - 760.0) / 2.0, my + (sh - 500.0) / 2.0 - 24.0),
                _ if is_top => (368.0, 592.0, mx + (sw - 368.0 - 12.0).max(12.0), my + inset + 6.0),
                _ => (368.0, 592.0, mx + (sw - 368.0 - 14.0).max(12.0), my + (sh - 592.0 - 78.0).max(inset + 6.0)),
            };
            let _ = win.set_size(LogicalSize::new(w_sz, h_sz));
            let _ = win.set_position(LogicalPosition::new(x.round(), y.round()));
        }
        let _ = win.show();
        let _ = win.set_focus();
        let _ = app.emit("panel-opened", &kind);
    }
}

#[tauri::command]
async fn scan_wifi_networks() -> Vec<WifiNetwork> {
    #[cfg(windows)]
    {
        use std::os::windows::process::CommandExt;
        let ps = r#"
$cur = ''
$iface = netsh wlan show interfaces 2>$null | Select-String '^\s*SSID\s*:\s*(.+)$'
if ($iface) { $cur = $iface.Matches[0].Groups[1].Value.Trim() }
$lines = netsh wlan show networks mode=bssid 2>$null
$ssid = ''; $sig = 0; $auth = ''
$seen = @{}
foreach ($ln in $lines) {
  if ($ln -match '^\s*SSID\s+\d+\s*:\s*(.*)$') {
    if ($ssid -and -not $seen.ContainsKey($ssid)) {
      $seen[$ssid] = $true
      $isC = if ($ssid -eq $cur) { '1' } else { '0' }
      $sec = if ($auth -match 'Open') { '0' } else { '1' }
      Write-Output "$ssid|$sig|$isC|$sec"
    }
    $ssid = $Matches[1].Trim(); $sig = 70; $auth = 'WPA2'
  } elseif ($ln -match '^\s*Authentication\s*:\s*(.+)$') {
    $auth = $Matches[1].Trim()
  } elseif ($ln -match '^\s*Signal\s*:\s*(\d+)%') {
    $sig = [int]$Matches[1]
  }
}
if ($ssid -and -not $seen.ContainsKey($ssid)) {
  $isC = if ($ssid -eq $cur) { '1' } else { '0' }
  $sec = if ($auth -match 'Open') { '0' } else { '1' }
  Write-Output "$ssid|$sig|$isC|$sec"
}
"#;
        if let Ok(out) = Command::new("powershell")
            .args(["-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", ps])
            .creation_flags(0x08000000)
            .output()
        {
            let mut list = Vec::new();
            for line in String::from_utf8_lossy(&out.stdout).lines() {
                let p: Vec<&str> = line.trim().splitn(4, '|').collect();
                if p.len() == 4 && !p[0].is_empty() {
                    list.push(WifiNetwork {
                        ssid: p[0].to_string(),
                        signal: p[1].parse().unwrap_or(70),
                        connected: p[2] == "1",
                        secured: p[3] == "1",
                    });
                }
            }
            list.sort_by(|a, b| b.connected.cmp(&a.connected).then(b.signal.cmp(&a.signal)));
            return list;
        }
    }
    vec![]
}

#[tauri::command]
async fn connect_wifi(ssid: String) {
    #[cfg(windows)]
    if !ssid.is_empty() {
        use std::os::windows::process::CommandExt;
        let _ = Command::new("netsh")
            .args(["wlan", "connect", &format!("name={}", ssid)])
            .creation_flags(0x08000000)
            .output();
    }
}

#[tauri::command]
async fn list_bluetooth_devices() -> Vec<BtDevice> {
    #[cfg(windows)]
    {
        use std::os::windows::process::CommandExt;
        let ps = r#"
Get-PnpDevice -Class Bluetooth -ErrorAction SilentlyContinue | Where-Object { $_.FriendlyName -and $_.FriendlyName -notmatch 'Enumerator|Adapter|Radio|Transport|RFCOMM|Protocol' } | Select-Object -First 14 | ForEach-Object {
  $ok = if ($_.Status -eq 'OK') { '1' } else { '0' }
  Write-Output ($_.FriendlyName + '|' + $ok + '|' + $_.Status)
}
"#;
        if let Ok(out) = Command::new("powershell")
            .args(["-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", ps])
            .creation_flags(0x08000000)
            .output()
        {
            let mut list = Vec::new();
            let mut seen = std::collections::HashSet::new();
            for line in String::from_utf8_lossy(&out.stdout).lines() {
                let p: Vec<&str> = line.trim().splitn(3, '|').collect();
                if p.len() == 3 && seen.insert(p[0].to_string()) {
                    list.push(BtDevice {
                        name: p[0].to_string(),
                        connected: p[1] == "1",
                        status: if p[1] == "1" { "Paired".into() } else { "Disconnected".into() },
                    });
                }
            }
            return list;
        }
    }
    vec![]
}

fn walk_user_files() -> Vec<FileIndexItem> {
    let mut out = Vec::new();
    let roots: Vec<(String, std::path::PathBuf)> = [
        ("Desktop", dirs::desktop_dir()),
        ("Downloads", dirs::download_dir()),
        ("Documents", dirs::document_dir()),
        ("Pictures", dirs::picture_dir()),
        ("Music", dirs::audio_dir()),
        ("Videos", dirs::video_dir()),
    ]
    .into_iter()
    .filter_map(|(n, p)| p.map(|pb| (n.to_string(), pb)))
    .collect();

    fn walk(dir: &Path, root_name: &str, depth: u8, out: &mut Vec<FileIndexItem>) {
        if depth == 0 || out.len() >= 3500 { return; }
        let Ok(rd) = fs::read_dir(dir) else { return };
        for entry in rd.flatten() {
            if out.len() >= 3500 { break; }
            let path = entry.path();
            let name = entry.file_name().to_string_lossy().to_string();
            if name.starts_with('.') || name == "node_modules" || name == "target" { continue; }
            let meta = entry.metadata().ok();
            let is_dir = meta.as_ref().map(|m| m.is_dir()).unwrap_or(false);
            let size = meta.as_ref().map(|m| m.len()).unwrap_or(0);
            let modified_secs = meta
                .and_then(|m| m.modified().ok())
                .and_then(|t| t.duration_since(std::time::UNIX_EPOCH).ok())
                .map(|d| d.as_secs())
                .unwrap_or(0);
            out.push(FileIndexItem {
                name,
                path: path.to_string_lossy().to_string(),
                folder: root_name.to_string(),
                is_dir,
                size,
                modified_secs,
            });
            if is_dir && depth > 1 {
                walk(&path, root_name, depth - 1, out);
            }
        }
    }

    for (rname, rpath) in roots {
        walk(&rpath, &rname, 3, &mut out);
    }
    out
}

#[tauri::command]
fn get_file_index(state: State<AppState>) -> Vec<FileIndexItem> {
    let mut guard = state.file_index.lock().unwrap();
    if guard.is_empty() {
        *guard = walk_user_files();
    }
    guard.clone()
}

fn sync_secondary_taskbars(app: &AppHandle, cfg: &AppConfig) {
    let want = cfg.enable_taskbar && cfg.taskbar_all_monitors;
    let monitors = app.available_monitors().unwrap_or_default();
    let primary_name = app.primary_monitor().ok().flatten().and_then(|m| m.name().cloned());

    let mut sec_idx = 0usize;
    for mon in &monitors {
        if primary_name.is_some() && mon.name() == primary_name.as_ref() {
            continue;
        }
        sec_idx += 1;
        let label = format!("taskbar-m{}", sec_idx);
        if !want {
            if let Some(w) = app.get_webview_window(&label) {
                let _ = w.close();
            }
            continue;
        }
        let scale = mon.scale_factor();
        let mx = mon.position().x as f64 / scale;
        let my = mon.position().y as f64 / scale;
        let sw = mon.size().width as f64 / scale;
        let sh = mon.size().height as f64 / scale;
        let inset = top_bar_inset(cfg);
        let (w_sz, h_sz, px, py) = match cfg.taskbar_edge.as_str() {
            "left" => (84.0, (sh - inset - 16.0).max(400.0), mx, my + inset + 8.0),
            "right" => (84.0, (sh - inset - 16.0).max(400.0), mx + (sw - 84.0).max(0.0), my + inset + 8.0),
            "top" => ((sw - 16.0).max(600.0), 84.0, mx + 8.0, my + inset),
            _ => ((sw - 16.0).max(600.0), 84.0, mx + 8.0, my + (sh - 84.0).max(0.0)),
        };
        if let Some(win) = app.get_webview_window(&label) {
            let _ = win.set_size(LogicalSize::new(w_sz, h_sz));
            let _ = win.set_position(LogicalPosition::new(px, py));
            let _ = win.show();
        } else {
            let _ = WebviewWindowBuilder::new(app, &label, WebviewUrl::App("taskbar.html".into()))
                .title("")
                .inner_size(w_sz, h_sz)
                .position(px, py)
                .decorations(false)
                .transparent(true)
                .always_on_top(true)
                .shadow(false)
                .skip_taskbar(true)
                .resizable(false)
                .build();
        }
    }
    if !want {
        for idx in (sec_idx + 1)..=6 {
            if let Some(w) = app.get_webview_window(&format!("taskbar-m{}", idx)) {
                let _ = w.close();
            }
        }
    }
}

fn position_menubar(app: &AppHandle, mb: &tauri::WebviewWindow, mode: &str, height: f64) {
    let mon_opt = pick_notch_monitor(app, mode)
        .or_else(|| mb.current_monitor().ok().flatten())
        .or_else(|| mb.primary_monitor().ok().flatten());
    if let Some(mon) = mon_opt {
        let scale = mon.scale_factor();
        let mx = mon.position().x as f64 / scale;
        let my = mon.position().y as f64 / scale;
        let sw = mon.size().width as f64 / scale;
        let _ = mb.set_size(LogicalSize::new(sw.max(600.0), height));
        let _ = mb.set_position(LogicalPosition::new(mx, my));
    }
}

fn position_taskbar(tb: &tauri::WebviewWindow, cfg: &AppConfig) {
    if let Ok(Some(mon)) = tb.current_monitor() {
        let scale = mon.scale_factor();
        let sw = mon.size().width as f64 / scale;
        let sh = mon.size().height as f64 / scale;
        let inset = top_bar_inset(cfg);
        match cfg.taskbar_edge.as_str() {
            "left" => {
                let w = 84.0;
                let h = (sh - inset - 16.0).max(400.0);
                let _ = tb.set_size(LogicalSize::new(w, h));
                let _ = tb.set_position(LogicalPosition::new(0.0, inset + 8.0));
            }
            "right" => {
                let w = 84.0;
                let h = (sh - inset - 16.0).max(400.0);
                let _ = tb.set_size(LogicalSize::new(w, h));
                let _ = tb.set_position(LogicalPosition::new((sw - w).max(0.0), inset + 8.0));
            }
            "top" => {
                let w = (sw - 16.0).max(600.0);
                let _ = tb.set_size(LogicalSize::new(w, 84.0));
                let _ = tb.set_position(LogicalPosition::new(8.0, inset));
            }
            _ => {
                let w = (sw - 16.0).max(600.0);
                let _ = tb.set_size(LogicalSize::new(w, 84.0));
                let _ = tb.set_position(LogicalPosition::new(8.0, (sh - 84.0).max(0.0)));
            }
        }
    }
}

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    let cfg = AppConfig::load();
    let wp = wallpaper::sample_active_wallpaper();

    tauri::Builder::default()
        .manage(AppState {
            config: Mutex::new(cfg.clone()),
            wallpaper: Mutex::new(wp),
            clipboard: Mutex::new(Vec::new()),
            coffee_on: Mutex::new(false),
            media: Mutex::new(MediaInfo::default()),
            win_pinned: Mutex::new(read_windows_pinned_exes()),
            quick: Mutex::new(QuickStatus::default()),
            start_catalog: Mutex::new(Vec::new()),
            file_index: Mutex::new(Vec::new()),
            indexer: indexer::SystemIndexer::new(),
        })
        .invoke_handler(tauri::generate_handler![
            get_config,
            save_config,
            get_wallpaper_info,
            refresh_wallpaper,
            set_notch_bounds,
            open_settings,
            quit_app,
            media_action,
            sample_cursor_color,
            open_ocr_overlay,
            capture_and_ocr,
            get_audio_sessions,
            set_app_volume,
            open_draw_overlay,
            save_voice_memo,
            trigger_win_start,
            trigger_win_search,
            trigger_win_notifications,
            trigger_win_action_bar,
            trigger_win_tray_overflow,
            trigger_show_desktop,
            trigger_win_cast,
            trigger_window_split,
            trigger_screen_record,
            trigger_stage_focus,
            open_calculator,
            set_menubar_height,
            get_audio_output_devices,
            set_audio_output_device,
            apply_mode_preset,
            run_system_tool,
            power_action,
            launch_new_instance,
            open_ms_settings,
            get_dock_apps,
            focus_or_launch_app,
            minimize_app,
            close_app,
            toggle_pin_app,
            trigger_win_task_view,
            paste_clipboard_text,
            copy_files_to_clipboard,
            browse_shelf_files,
            copy_to_clipboard,
            toggle_coffee,
            load_notes,
            save_notes,
            toggle_widget,
            set_taskbar_height,
            trigger_win_emoji,
            open_touch_keyboard,
            save_widget_pos,
            open_path,
            open_settings_tab,
            get_window_preview,
            run_as_admin,
            close_all_windows,
            reorder_pinned_apps,
            search_web,
            get_quick_status,
            set_master_volume,
            set_brightness,
            set_power_mode,
            get_start_catalog,
            get_username,
            open_user_folder,
            open_file_location,
            run_shell_command,
            hide_floating_panels,
            toggle_floating_panel,
            scan_wifi_networks,
            connect_wifi,
            list_bluetooth_devices,
            get_file_index,
            search_everything,
            trigger_reindex,
            resize_widget,
            check_for_update,
            download_and_install_update,
            toggle_plugin,
            export_settings,
            import_settings
        ])
        .setup(move |app| {
            // System Tray with Cozy Cat Icon
            let open_i = MenuItem::with_id(app, "open", "Open AetherNotch Settings", true, None::<&str>)?;
            let toggle_n = MenuItem::with_id(app, "notch", "Toggle Dynamic Island", true, None::<&str>)?;
            let toggle_t = MenuItem::with_id(app, "taskbar", "Toggle Obsidian Taskbar", true, None::<&str>)?;
            let quit_i = MenuItem::with_id(app, "quit", "Quit AetherNotch", true, None::<&str>)?;
            let menu = Menu::with_items(app, &[&open_i, &toggle_n, &toggle_t, &quit_i])?;

            let mut tray_builder = TrayIconBuilder::new()
                .menu(&menu)
                .tooltip("AetherNotch — Click to open Settings")
                .on_menu_event(|app, ev| match ev.id.as_ref() {
                    "open" => open_settings(app.clone()),
                    "notch" => {
                        let st = app.state::<AppState>();
                        let mut c = st.config.lock().unwrap().clone();
                        c.enable_notch = !c.enable_notch;
                        save_config(app.clone(), st, c);
                    }
                    "taskbar" => {
                        let st = app.state::<AppState>();
                        let mut c = st.config.lock().unwrap().clone();
                        c.enable_taskbar = !c.enable_taskbar;
                        save_config(app.clone(), st, c);
                    }
                    "quit" => quit_app(app.clone()),
                    _ => {}
                })
                .on_tray_icon_event(|tray, event| {
                    if let TrayIconEvent::Click {
                        button: MouseButton::Left,
                        button_state: MouseButtonState::Up,
                        ..
                    } = event
                    {
                        open_settings(tray.app_handle().clone());
                    }
                });

            if let Some(icon) = app.default_window_icon() {
                tray_builder = tray_builder.icon(icon.clone());
            }
            let _ = tray_builder.build(app);

            // Auto-hide floating panels when user clicks outside
            for lbl in ["start", "search", "quicksettings"] {
                if let Some(panel) = app.get_webview_window(lbl) {
                    let p_clone = panel.clone();
                    panel.on_window_event(move |ev| {
                        if let WindowEvent::Focused(false) = ev {
                            let _ = p_clone.hide();
                        }
                    });
                }
            }

            // Hide Settings to tray when user closes it
            if let Some(settings) = app.get_webview_window("settings") {
                let s_clone = settings.clone();
                settings.on_window_event(move |ev| {
                    if let WindowEvent::CloseRequested { api, .. } = ev {
                        api.prevent_close();
                        let _ = s_clone.hide();
                    }
                });
            }

            // Position Notch & Taskbar on startup
            if let Some(notch) = app.get_webview_window("notch") {
                set_notch_bounds(app.handle().clone(), app.state::<AppState>(), 340.0, 64.0, 0.0);
                if cfg.enable_notch {
                    let _ = notch.show();
                } else {
                    let _ = notch.hide();
                }
            }
            win32::set_native_taskbar_visible(!(cfg.enable_taskbar && cfg.hide_native_taskbar));
            if let Some(mb) = app.get_webview_window("menubar") {
                position_menubar(app.handle(), &mb, &cfg.monitor_mode, 34.0);
                if cfg.enable_menubar {
                    let _ = mb.show();
                } else {
                    let _ = mb.hide();
                }
            }
            if let Some(tb) = app.get_webview_window("taskbar") {
                position_taskbar(&tb, &cfg);
                if cfg.enable_taskbar {
                    let _ = tb.show();
                } else {
                    let _ = tb.hide();
                }
            }
            sync_secondary_taskbars(app.handle(), &cfg);

            // Restore saved Desktop Widgets
            for pl in &cfg.active_widgets {
                spawn_widget_window(app.handle(), pl, cfg.widgets_locked);
            }

            // Native Win32 Global Hotkeys (Alt+Space Search, Alt+N Island, Alt+Shift+O OCR)
            let hk_handle = app.handle().clone();
            win32::start_global_hotkey_listener(move |id| {
                let enabled = hk_handle.state::<AppState>().config.lock().unwrap().enable_global_hotkeys;
                if !enabled { return; }
                match id {
                    1 => toggle_floating_panel(hk_handle.clone(), hk_handle.state::<AppState>(), "search".into(), None),
                    2 => { let _ = hk_handle.emit("toggle-island", true); }
                    3 => open_ocr_overlay(hk_handle.clone()),
                    4 => {
                        let st = hk_handle.state::<AppState>();
                        let mut c = st.config.lock().unwrap().clone();
                        c.widgets_locked = !c.widgets_locked;
                        let locked_now = c.widgets_locked;
                        save_config(hk_handle.clone(), st, c);
                        let _ = hk_handle.emit("hud-event", serde_json::json!({
                            "title": if locked_now { "Widgets Locked" } else { "Widgets Unlocked" },
                            "sub": if locked_now { "Click-through enabled (Alt+Shift+W to unlock)" } else { "Draggable & resizable (Alt+Shift+W to lock)" },
                            "color": if locked_now { "#f59e0b" } else { "#34d399" }
                        }));
                    }
                    _ => {}
                }
            });

            // Background telemetry, clipboard & wallpaper-change watcher
            let handle = app.handle().clone();
            std::thread::spawn(move || {
                let mut sys = System::new_all();
                let mut disks = Disks::new_with_refreshed_list();
                let mut networks = Networks::new_with_refreshed_list();
                let mut last_clip = String::new();
                let mut last_wp_path = String::new();
                let mut tick: u64 = 0;
                let mut last_mon_key = String::new();
                let mut disk_used_pct: u32 = 0;
                let mut net_up_kbps: u32 = 0;
                let mut net_down_kbps: u32 = 0;
                let mut prev_rx: u64 = 0;
                let mut prev_tx: u64 = 0;
                let mut last_net_sample = std::time::Instant::now();

                loop {
                    std::thread::sleep(Duration::from_millis(320));
                    tick += 1;
                    if tick % 5 == 0 {
                        let st = handle.state::<AppState>();
                        let c = st.config.lock().unwrap();
                        if c.enable_taskbar && c.hide_native_taskbar {
                            win32::enforce_native_taskbar_hidden();
                        }
                    }

                    sys.refresh_cpu_usage();
                    sys.refresh_memory();
                    let cpu = sys.global_cpu_usage().round() as u32;
                    let total_mem = sys.total_memory().max(1);
                    let ram = ((sys.used_memory() as f64 / total_mem as f64) * 100.0).round() as u32;

                    // Network throughput (actual elapsed time)
                    if tick % 3 == 0 {
                        networks.refresh(false);
                        let now_inst = std::time::Instant::now();
                        let elapsed = now_inst.duration_since(last_net_sample).as_secs_f64().max(0.2);
                        last_net_sample = now_inst;
                        let mut rx: u64 = 0;
                        let mut tx: u64 = 0;
                        for (_name, data) in &networks {
                            rx = rx.saturating_add(data.total_received());
                            tx = tx.saturating_add(data.total_transmitted());
                        }
                        if prev_rx > 0 && rx >= prev_rx {
                            net_down_kbps = (((rx - prev_rx) as f64 / elapsed) / 1024.0).round() as u32;
                        }
                        if prev_tx > 0 && tx >= prev_tx {
                            net_up_kbps = (((tx - prev_tx) as f64 / elapsed) / 1024.0).round() as u32;
                        }
                        prev_rx = rx;
                        prev_tx = tx;
                    }

                    // Disk usage (every ~12s)
                    if tick == 1 || tick % 38 == 0 {
                        disks.refresh(false);
                        let mut total_sp: u64 = 0;
                        let mut avail_sp: u64 = 0;
                        for d in &disks {
                            total_sp = total_sp.saturating_add(d.total_space());
                            avail_sp = avail_sp.saturating_add(d.available_space());
                        }
                        if total_sp > 0 {
                            let used = total_sp.saturating_sub(avail_sp);
                            disk_used_pct = ((used as f64 / total_sp as f64) * 100.0).round() as u32;
                        }
                    }

                    // Clipboard poll (every ~1s to avoid lock contention with other apps)
                    if tick % 3 == 0 {
                        if let Ok(mut cb) = arboard::Clipboard::new() {
                            if let Ok(txt) = cb.get_text() {
                                let trimmed = txt.trim().to_string();
                                if !trimmed.is_empty() && trimmed != last_clip {
                                    last_clip = trimmed.clone();
                                    let st = handle.state::<AppState>();
                                    let mut hist = st.clipboard.lock().unwrap();
                                    hist.retain(|x| x != &trimmed);
                                    hist.insert(0, trimmed.clone());
                                    hist.truncate(20);
                                    let _ = handle.emit("hud-event", serde_json::json!({
                                        "title": "Copied to clipboard",
                                        "sub": trimmed.chars().take(46).collect::<String>(),
                                        "color": "#e87a35"
                                    }));
                                }
                            }
                        }
                    }

                    // Wallpaper watcher (every ~5s)
                    if tick % 8 == 1 {
                        let cur_wp = win32::get_wallpaper_path();
                        if !cur_wp.is_empty() && cur_wp != last_wp_path {
                            last_wp_path = cur_wp;
                            let wp_info = wallpaper::sample_active_wallpaper();
                            let st = handle.state::<AppState>();
                            *st.wallpaper.lock().unwrap() = wp_info.clone();
                            let _ = handle.emit("wallpaper-changed", &wp_info);
                        }
                    }

                    // Keep Windows native taskbar hidden when enabled (Windows 11 explorer.exe re-shows it on flyouts)
                    if tick % 2 == 0 {
                        let (hide_native, pin_w, active_ids, mon_mode) = {
                            let st = handle.state::<AppState>();
                            let c = st.config.lock().unwrap();
                            (
                                c.enable_taskbar && c.hide_native_taskbar,
                                c.widgets_pin_to_desktop,
                                c.active_widgets.iter().map(|w| w.id.clone()).collect::<Vec<_>>(),
                                c.monitor_mode.clone(),
                            )
                        };
                        if hide_native {
                            win32::enforce_native_taskbar_hidden();
                        }
                        #[cfg(windows)]
                        if pin_w && !active_ids.is_empty() {
                            for wid in &active_ids {
                                if let Some(w) = handle.get_webview_window(&format!("widget-{}", wid)) {
                                    if let Ok(hwnd) = w.hwnd() {
                                        win32::pin_window_to_desktop(hwnd.0 as isize as i64, true);
                                    }
                                }
                            }
                        }
                        if mon_mode == "cursor" {
                            if let Some(m) = pick_notch_monitor(&handle, "cursor") {
                                let mk = format!("{},{}", m.position().x, m.position().y);
                                if !last_mon_key.is_empty() && mk != last_mon_key {
                                    let _ = handle.emit("monitor-changed", &mk);
                                }
                                last_mon_key = mk;
                            }
                        }
                    }

                    // Refresh Windows pinned apps every ~20s
                    if tick % 30 == 10 {
                        let pins = read_windows_pinned_exes();
                        if !pins.is_empty() {
                            let st = handle.state::<AppState>();
                            *st.win_pinned.lock().unwrap() = pins;
                        }
                    }

                    // Poll live SMTC Media every ~3.2s
                    if tick % 5 == 1 {
                        let m = query_smtc_media();
                        let st = handle.state::<AppState>();
                        *st.media.lock().unwrap() = m;
                    }

                    // Poll live Quick Status (Wi-Fi/Ethernet, Mic/Cam privacy, Volume, Brightness) every ~5.8s
                    if tick % 9 == 2 {
                        let qs = query_quick_status_sync();
                        let st = handle.state::<AppState>();
                        *st.quick.lock().unwrap() = qs;
                    }

                    let st = handle.state::<AppState>();
                    let payload = LiveTelemetry {
                        cpu,
                        ram,
                        disk_used: disk_used_pct,
                        net_up_kbps,
                        net_down_kbps,
                        active_app_name: win32::get_foreground_app_name(),
                        battery: win32::get_battery_status(),
                        desktop: win32::get_desktop_state(),
                        wallpaper: st.wallpaper.lock().unwrap().clone(),
                        clipboard: st.clipboard.lock().unwrap().clone(),
                        coffee_on: *st.coffee_on.lock().unwrap(),
                        media: st.media.lock().unwrap().clone(),
                        quick: st.quick.lock().unwrap().clone(),
                    };
                    let _ = handle.emit("telemetry", &payload);
                }
            });

            Ok(())
        })
        .run(tauri::generate_context!())
        .expect("error while running AetherNotch");
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn top_bar_inset_tracks_menubar_flag() {
        let mut cfg = AppConfig::default();
        cfg.enable_menubar = true;
        assert_eq!(top_bar_inset(&cfg), 34.0);
        cfg.enable_menubar = false;
        assert_eq!(top_bar_inset(&cfg), 0.0);
    }
}
