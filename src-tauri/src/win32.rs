use base64::{engine::general_purpose::STANDARD as B64, Engine as _};
use serde::Serialize;
use std::collections::HashMap;
use std::io::Cursor;
use std::sync::{Mutex, OnceLock};

#[derive(Debug, Clone, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct WindowItem {
    pub hwnd: i64,
    pub title: String,
    pub active: bool,
}

#[derive(Debug, Clone, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct RunningApp {
    pub hwnd: i64,
    pub pid: u32,
    pub title: String,
    pub exe: String,
    pub icon: String,
    pub active: bool,
    pub running: bool,
    pub pinned: bool,
    pub windows: Vec<WindowItem>,
}

#[derive(Debug, Clone, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct BatteryStatus {
    pub percent: u8,
    pub charging: bool,
    pub remaining_mins: i32,
}

#[derive(Debug, Clone, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct PixelColor {
    pub hex: String,
    pub r: u8,
    pub g: u8,
    pub b: u8,
    pub x: i32,
    pub y: i32,
}

#[derive(Debug, Clone, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct DesktopState {
    pub cursor_x: i32,
    pub cursor_y: i32,
    pub screen_w: i32,
    pub screen_h: i32,
    pub fg_maximized: bool,
    pub fg_fullscreen: bool,
    pub on_desktop: bool,
}

static ICON_CACHE: OnceLock<Mutex<HashMap<String, String>>> = OnceLock::new();
static LAST_EXT_FG: OnceLock<Mutex<i64>> = OnceLock::new();
static LAST_ON_DESKTOP: OnceLock<Mutex<bool>> = OnceLock::new();
fn last_ext_fg() -> &'static Mutex<i64> { LAST_EXT_FG.get_or_init(|| Mutex::new(0)) }
fn last_on_desktop() -> &'static Mutex<bool> { LAST_ON_DESKTOP.get_or_init(|| Mutex::new(true)) }

fn icon_cache() -> &'static Mutex<HashMap<String, String>> {
    ICON_CACHE.get_or_init(|| Mutex::new(HashMap::new()))
}

#[cfg(windows)]
mod imp {
    use super::*;
    use std::ffi::OsStr;
    use std::os::windows::ffi::OsStrExt;
    use std::ptr::{null, null_mut};
    use windows_sys::Win32::Foundation::{BOOL, CloseHandle, HWND, LPARAM, POINT, RECT};
    use windows_sys::Win32::Graphics::Dwm::{DwmGetWindowAttribute, DWMWA_CLOAKED};
    use windows_sys::Win32::Graphics::Gdi::{
        CreateCompatibleBitmap, CreateCompatibleDC, DeleteDC, DeleteObject, GetDC, GetDIBits,
        GetObjectW, GetPixel, ReleaseDC, SelectObject, BITMAP, BITMAPINFO, BITMAPINFOHEADER,
        BI_RGB, DIB_RGB_COLORS, HDC,
    };
    use windows_sys::Win32::System::Power::{
        GetSystemPowerStatus, SetThreadExecutionState, ES_CONTINUOUS, ES_DISPLAY_REQUIRED,
        ES_SYSTEM_REQUIRED, SYSTEM_POWER_STATUS,
    };
    use windows_sys::Win32::System::Registry::{
        RegCloseKey, RegDeleteValueW, RegOpenKeyExW, RegQueryValueExW, RegSetValueExW, HKEY,
        HKEY_CURRENT_USER, KEY_QUERY_VALUE, KEY_SET_VALUE, REG_SZ,
    };
    use windows_sys::Win32::System::Threading::{
        GetCurrentProcessId, OpenProcess, QueryFullProcessImageNameW,
        PROCESS_QUERY_LIMITED_INFORMATION,
    };
    use windows_sys::Win32::UI::Input::KeyboardAndMouse::{
        keybd_event, RegisterHotKey, KEYEVENTF_KEYUP, VK_LWIN,
    };
    use windows_sys::Win32::UI::Shell::{ExtractIconExW, SHAppBarMessage, ABM_SETSTATE, ABS_AUTOHIDE, APPBARDATA, SHFILEINFOW, SHGFI_ICON, SHGFI_LARGEICON};
    use windows_sys::Win32::UI::WindowsAndMessaging::{
        DestroyIcon, EnumChildWindows, EnumWindows, FindWindowExW, FindWindowW, GetClassNameW, GetCursorPos, GetForegroundWindow,
        GetIconInfo, GetSystemMetrics, GetWindowLongW, GetWindowRect, GetWindowTextLengthW,
        GetWindowTextW, GetWindowThreadProcessId, IsIconic, IsWindowVisible, IsZoomed,
        PostMessageW, SendMessageTimeoutW, SetForegroundWindow, SetLayeredWindowAttributes, SetWindowLongPtrW, SetWindowPos, ShowWindow, GWLP_HWNDPARENT, ICON_BIG, ICON_SMALL2, LWA_ALPHA, SMTO_ABORTIFHUNG, WM_GETICON, WS_EX_LAYERED, SWP_NOACTIVATE, SWP_NOMOVE, SWP_NOSIZE, SWP_SHOWWINDOW, SystemParametersInfoW, GWL_EXSTYLE, HICON,
        ICONINFO, SM_CXSCREEN, SM_CYSCREEN, SPI_GETDESKWALLPAPER, SW_HIDE, SW_MINIMIZE,
        GetMessageW, MSG, SW_RESTORE, SW_SHOW, WM_CLOSE, WM_HOTKEY, WS_EX_TOOLWINDOW,
    };

    #[link(name = "user32")]
    extern "system" {
        fn PrintWindow(hwnd: HWND, hdc_blt: HDC, n_flags: u32) -> BOOL;
    }

    #[link(name = "shell32")]
    extern "system" {
        fn SHGetFileInfoW(
            psz_path: *const u16,
            dw_file_attributes: u32,
            psfi: *mut SHFILEINFOW,
            cb_file_info: u32,
            u_flags: u32,
        ) -> usize;
    }

    fn to_wide(s: &str) -> Vec<u16> {
        OsStr::new(s).encode_wide().chain(std::iter::once(0)).collect()
    }

    pub fn get_wallpaper_path() -> String {
        let mut buf = vec![0u16; 512];
        unsafe {
            let ok = SystemParametersInfoW(
                SPI_GETDESKWALLPAPER,
                buf.len() as u32,
                buf.as_mut_ptr() as *mut _,
                0,
            );
            if ok != 0 {
                let len = buf.iter().position(|&c| c == 0).unwrap_or(buf.len());
                return String::from_utf16_lossy(&buf[..len]);
            }
        }
        String::new()
    }

    pub fn get_battery_status() -> BatteryStatus {
        unsafe {
            let mut sps: SYSTEM_POWER_STATUS = std::mem::zeroed();
            if GetSystemPowerStatus(&mut sps) != 0 {
                let pct = if sps.BatteryLifePercent <= 100 {
                    sps.BatteryLifePercent
                } else {
                    100
                };
                let charging = sps.ACLineStatus == 1;
                let rem = if !charging && sps.BatteryLifeTime != u32::MAX && sps.BatteryLifeTime > 0 {
                    (sps.BatteryLifeTime / 60) as i32
                } else {
                    -1
                };
                return BatteryStatus {
                    percent: pct,
                    charging,
                    remaining_mins: rem,
                };
            }
        }
        BatteryStatus { percent: 100, charging: true, remaining_mins: -1 }
    }

    pub fn get_desktop_state() -> DesktopState {
        unsafe {
            let mut pt = POINT { x: 0, y: 0 };
            GetCursorPos(&mut pt);
            let sw = GetSystemMetrics(SM_CXSCREEN);
            let sh = GetSystemMetrics(SM_CYSCREEN);
            let fg = GetForegroundWindow();
            let mut fg_max = false;
            let mut fg_fs = false;
            let mut on_desktop = fg.is_null();
            if !fg.is_null() {
                let mut pid = 0u32;
                GetWindowThreadProcessId(fg, &mut pid);
                if pid == GetCurrentProcessId() {
                    // Keep previous desktop state when interacting with AetherNotch itself
                    on_desktop = last_on_desktop().lock().map(|g| *g).unwrap_or(false);
                } else {
                    let mut cbuf = [0u16; 64];
                    let clen = GetClassNameW(fg, cbuf.as_mut_ptr(), cbuf.len() as i32);
                    let cls = if clen > 0 { String::from_utf16_lossy(&cbuf[..clen as usize]) } else { String::new() };
                    if cls == "Progman" || cls == "WorkerW" {
                        on_desktop = true;
                        if let Ok(mut g) = last_ext_fg().lock() { *g = 0; }
                    } else if cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd" {
                        on_desktop = last_on_desktop().lock().map(|g| *g).unwrap_or(false);
                    } else {
                        on_desktop = false;
                        if let Ok(mut g) = last_ext_fg().lock() { *g = fg as isize as i64; }
                        fg_max = IsZoomed(fg) != 0;
                        let mut rc = RECT { left: 0, top: 0, right: 0, bottom: 0 };
                        if GetWindowRect(fg, &mut rc) != 0 {
                            let w = rc.right - rc.left;
                            let h = rc.bottom - rc.top;
                            if w >= sw && h >= sh && !fg_max {
                                fg_fs = true;
                            }
                        }
                    }
                    if let Ok(mut d) = last_on_desktop().lock() { *d = on_desktop; }
                }
            }
            DesktopState {
                cursor_x: pt.x,
                cursor_y: pt.y,
                screen_w: sw,
                screen_h: sh,
                fg_maximized: fg_max,
                fg_fullscreen: fg_fs,
                on_desktop,
            }
        }
    }

    pub fn send_vk(vk: u8) {
        unsafe {
            keybd_event(vk, 0, 0, 0);
            keybd_event(vk, 0, KEYEVENTF_KEYUP, 0);
        }
    }

    pub fn sample_cursor_pixel() -> PixelColor {
        unsafe {
            let mut pt = POINT { x: 0, y: 0 };
            GetCursorPos(&mut pt);
            let hdc = GetDC(null_mut());
            let cref = if !hdc.is_null() { GetPixel(hdc, pt.x, pt.y) } else { 0 };
            if !hdc.is_null() { ReleaseDC(null_mut(), hdc); }
            let r = (cref & 0xFF) as u8;
            let g = ((cref >> 8) & 0xFF) as u8;
            let b = ((cref >> 16) & 0xFF) as u8;
            PixelColor {
                hex: format!("#{:02X}{:02X}{:02X}", r, g, b),
                r, g, b, x: pt.x, y: pt.y
            }
        }
    }

    pub fn capture_window_thumbnail(hwnd_val: i64) -> String {
        if hwnd_val == 0 {
            return String::new();
        }
        unsafe {
            let hwnd = hwnd_val as isize as HWND;
            if IsWindowVisible(hwnd) == 0 || IsIconic(hwnd) != 0 {
                return String::new();
            }
            let mut rc = RECT { left: 0, top: 0, right: 0, bottom: 0 };
            if GetWindowRect(hwnd, &mut rc) == 0 {
                return String::new();
            }
            let w = (rc.right - rc.left).clamp(1, 3840) as u32;
            let h = (rc.bottom - rc.top).clamp(1, 2160) as u32;
            if w < 20 || h < 20 {
                return String::new();
            }

            let screen_dc = GetDC(null_mut());
            if screen_dc.is_null() {
                return String::new();
            }
            let mem_dc = CreateCompatibleDC(screen_dc);
            let hbm = CreateCompatibleBitmap(screen_dc, w as i32, h as i32);
            if mem_dc.is_null() || hbm.is_null() {
                if !hbm.is_null() { DeleteObject(hbm as *mut _); }
                if !mem_dc.is_null() { DeleteDC(mem_dc); }
                ReleaseDC(null_mut(), screen_dc);
                return String::new();
            }

            let old = SelectObject(mem_dc, hbm as *mut _);
            // PW_RENDERFULLCONTENT = 2 captures DWM/WebView/DirectComposition windows
            let ok = PrintWindow(hwnd, mem_dc, 2);

            let mut bi: BITMAPINFO = std::mem::zeroed();
            bi.bmiHeader.biSize = std::mem::size_of::<BITMAPINFOHEADER>() as u32;
            bi.bmiHeader.biWidth = w as i32;
            bi.bmiHeader.biHeight = -(h as i32);
            bi.bmiHeader.biPlanes = 1;
            bi.bmiHeader.biBitCount = 32;
            bi.bmiHeader.biCompression = BI_RGB;

            let mut bgra = vec![0u8; (w * h * 4) as usize];
            let lines = if ok != 0 {
                GetDIBits(mem_dc, hbm, 0, h, bgra.as_mut_ptr() as *mut _, &mut bi, DIB_RGB_COLORS)
            } else {
                0
            };

            SelectObject(mem_dc, old);
            DeleteObject(hbm as *mut _);
            DeleteDC(mem_dc);
            ReleaseDC(null_mut(), screen_dc);

            if lines == 0 {
                return String::new();
            }

            for px in bgra.chunks_exact_mut(4) {
                px.swap(0, 2);
                px[3] = 255;
            }

            if let Some(img) = image::RgbaImage::from_raw(w, h, bgra) {
                let tw = 220u32;
                let th = ((h as f64 / w as f64) * tw as f64).round().clamp(80.0, 140.0) as u32;
                let thumb = image::imageops::resize(&img, tw, th, image::imageops::FilterType::Triangle);
                let rgb = image::DynamicImage::ImageRgba8(thumb).to_rgb8();
                let mut jpg_bytes = Cursor::new(Vec::new());
                if rgb.write_to(&mut jpg_bytes, image::ImageFormat::Jpeg).is_ok() {
                    return format!("data:image/jpeg;base64,{}", B64.encode(jpg_bytes.into_inner()));
                }
            }
            String::new()
        }
    }

    pub fn paste_into_last_window() {
        let target = last_ext_fg().lock().map(|g| *g).unwrap_or(0);
        if target != 0 {
            focus_window(target);
            std::thread::sleep(std::time::Duration::from_millis(90));
        }
        unsafe {
            keybd_event(0x11, 0, 0, 0); // VK_CONTROL
            keybd_event(0x56, 0, 0, 0); // V
            keybd_event(0x56, 0, KEYEVENTF_KEYUP, 0);
            keybd_event(0x11, 0, KEYEVENTF_KEYUP, 0);
        }
    }

    pub fn send_win_key(second_vk: Option<u8>) {
        unsafe {
            keybd_event(VK_LWIN as u8, 0, 0, 0);
            if let Some(vk) = second_vk {
                keybd_event(vk, 0, 0, 0);
                keybd_event(vk, 0, KEYEVENTF_KEYUP, 0);
            }
            keybd_event(VK_LWIN as u8, 0, KEYEVENTF_KEYUP, 0);
        }
    }

    pub fn send_win_alt_key(vk: u8) {
        unsafe {
            keybd_event(VK_LWIN as u8, 0, 0, 0);
            keybd_event(0x12, 0, 0, 0); // VK_MENU (Alt)
            keybd_event(vk, 0, 0, 0);
            keybd_event(vk, 0, KEYEVENTF_KEYUP, 0);
            keybd_event(0x12, 0, KEYEVENTF_KEYUP, 0);
            keybd_event(VK_LWIN as u8, 0, KEYEVENTF_KEYUP, 0);
        }
    }

    pub fn get_foreground_app_name() -> String {
        unsafe {
            let fg = GetForegroundWindow();
            if fg.is_null() { return "Finder".into(); }
            let mut pid = 0u32;
            GetWindowThreadProcessId(fg, &mut pid);
            if pid == GetCurrentProcessId() {
                let last = last_ext_fg().lock().map(|g| *g).unwrap_or(0);
                if last == 0 { return "Finder".into(); }
                let h = last as isize as HWND;
                let mut lpid = 0u32;
                GetWindowThreadProcessId(h, &mut lpid);
                if lpid == 0 { return "Finder".into(); }
                let exe = get_exe_path(lpid);
                return std::path::Path::new(&exe)
                    .file_stem()
                    .and_then(|s| s.to_str())
                    .map(|s| {
                        let low = s.to_lowercase();
                        if low == "explorer" { "Finder".into() }
                        else {
                            let mut c = s.chars();
                            match c.next() {
                                None => "Finder".into(),
                                Some(f) => f.to_uppercase().collect::<String>() + c.as_str(),
                            }
                        }
                    })
                    .unwrap_or_else(|| "Finder".into());
            }
            let mut cbuf = [0u16; 64];
            let clen = GetClassNameW(fg, cbuf.as_mut_ptr(), cbuf.len() as i32);
            let cls = if clen > 0 { String::from_utf16_lossy(&cbuf[..clen as usize]) } else { String::new() };
            if cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" {
                return "Finder".into();
            }
            let exe = get_exe_path(pid);
            std::path::Path::new(&exe)
                .file_stem()
                .and_then(|s| s.to_str())
                .map(|s| {
                    let low = s.to_lowercase();
                    if low == "explorer" { "Finder".into() }
                    else {
                        let mut c = s.chars();
                        match c.next() {
                            None => "Finder".into(),
                            Some(f) => f.to_uppercase().collect::<String>() + c.as_str(),
                        }
                    }
                })
                .unwrap_or_else(|| "Finder".into())
        }
    }

    pub fn stage_minimize_others() {
        let keep = unsafe {
            let fg = GetForegroundWindow();
            let mut pid = 0u32;
            if !fg.is_null() { GetWindowThreadProcessId(fg, &mut pid); }
            if pid == GetCurrentProcessId() {
                last_ext_fg().lock().map(|g| *g).unwrap_or(0)
            } else {
                fg as isize as i64
            }
        };
        for app in list_running_apps() {
            for w in app.windows {
                if w.hwnd != keep {
                    minimize_window(w.hwnd);
                }
            }
        }
    }

    unsafe fn apply_tray_visibility(hwnd: HWND, visible: bool) {
        let ex = GetWindowLongW(hwnd, GWL_EXSTYLE) as u32;
        if !visible {
            if (ex & WS_EX_LAYERED) == 0 {
                SetWindowLongPtrW(hwnd, GWL_EXSTYLE, (ex | WS_EX_LAYERED) as isize);
            }
            SetLayeredWindowAttributes(hwnd, 0, 0, LWA_ALPHA);
            if IsWindowVisible(hwnd) != 0 {
                ShowWindow(hwnd, SW_HIDE);
            }
        } else {
            if (ex & WS_EX_LAYERED) != 0 {
                SetLayeredWindowAttributes(hwnd, 0, 255, LWA_ALPHA);
            }
            ShowWindow(hwnd, SW_SHOW);
        }
    }

    pub fn set_native_taskbar_visible(visible: bool) {
        let cls = to_wide("Shell_TrayWnd");
        let sec = to_wide("Shell_SecondaryTrayWnd");
        unsafe {
            let hwnd = FindWindowW(cls.as_ptr(), null());
            if !hwnd.is_null() {
                let mut abd: APPBARDATA = std::mem::zeroed();
                abd.cbSize = std::mem::size_of::<APPBARDATA>() as u32;
                abd.hWnd = hwnd;
                abd.lParam = if visible { 0 } else { ABS_AUTOHIDE as isize };
                SHAppBarMessage(ABM_SETSTATE, &mut abd);
                apply_tray_visibility(hwnd, visible);
            }
            let mut prev: HWND = null_mut();
            loop {
                let sh = FindWindowExW(null_mut(), prev, sec.as_ptr(), null());
                if sh.is_null() { break; }
                apply_tray_visibility(sh, visible);
                prev = sh;
            }
        }
    }

    pub fn enforce_native_taskbar_hidden() {
        let cls = to_wide("Shell_TrayWnd");
        let sec = to_wide("Shell_SecondaryTrayWnd");
        unsafe {
            let hwnd = FindWindowW(cls.as_ptr(), null());
            if !hwnd.is_null() {
                apply_tray_visibility(hwnd, false);
            }
            let mut prev: HWND = null_mut();
            loop {
                let sh = FindWindowExW(null_mut(), prev, sec.as_ptr(), null());
                if sh.is_null() { break; }
                apply_tray_visibility(sh, false);
                prev = sh;
            }
        }
    }

    pub fn focus_window(hwnd_val: i64) {
        if hwnd_val == 0 {
            return;
        }
        unsafe {
            let hwnd = hwnd_val as isize as HWND;
            if IsIconic(hwnd) != 0 {
                ShowWindow(hwnd, SW_RESTORE);
            }
            SetForegroundWindow(hwnd);
            if let Ok(mut g) = last_ext_fg().lock() { *g = hwnd_val; }
        }
    }

    pub fn toggle_focus_window(hwnd_val: i64) {
        if hwnd_val == 0 {
            return;
        }
        let was_active = last_ext_fg().lock().map(|g| *g == hwnd_val).unwrap_or(false);
        unsafe {
            let hwnd = hwnd_val as isize as HWND;
            if was_active && IsIconic(hwnd) == 0 {
                ShowWindow(hwnd, SW_MINIMIZE);
                if let Ok(mut g) = last_ext_fg().lock() { *g = 0; }
            } else {
                if IsIconic(hwnd) != 0 {
                    ShowWindow(hwnd, SW_RESTORE);
                }
                SetForegroundWindow(hwnd);
                if let Ok(mut g) = last_ext_fg().lock() { *g = hwnd_val; }
            }
        }
    }

    pub fn minimize_window(hwnd_val: i64) {
        if hwnd_val == 0 {
            return;
        }
        unsafe {
            ShowWindow(hwnd_val as isize as HWND, SW_MINIMIZE);
        }
    }

    pub fn close_window(hwnd_val: i64) {
        if hwnd_val == 0 {
            return;
        }
        unsafe {
            PostMessageW(hwnd_val as isize as HWND, WM_CLOSE, 0, 0);
        }
    }

    pub fn set_coffee_mode(enabled: bool) {
        unsafe {
            if enabled {
                SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED);
            } else {
                SetThreadExecutionState(ES_CONTINUOUS);
            }
        }
    }

    pub fn set_startup_registry(enabled: bool) {
        let subkey = to_wide(r"Software\Microsoft\Windows\CurrentVersion\Run");
        let name = to_wide("AetherNotch");
        unsafe {
            let mut hkey: HKEY = null_mut();
            if RegOpenKeyExW(HKEY_CURRENT_USER, subkey.as_ptr(), 0, KEY_SET_VALUE, &mut hkey) == 0 {
                if enabled {
                    if let Ok(exe) = std::env::current_exe() {
                        let val = to_wide(&format!("\"{}\"", exe.display()));
                        let bytes = (val.len() * 2) as u32;
                        RegSetValueExW(hkey, name.as_ptr(), 0, REG_SZ, val.as_ptr() as *const u8, bytes);
                    }
                } else {
                    RegDeleteValueW(hkey, name.as_ptr());
                }
                RegCloseKey(hkey);
            }
        }
    }


    struct ChildCtx {
        frame_pid: u32,
        real_pid: u32,
    }

    unsafe extern "system" fn enum_child_proc(hwnd: HWND, lparam: LPARAM) -> BOOL {
        let ctx = &mut *(lparam as *mut ChildCtx);
        let mut cpid = 0u32;
        GetWindowThreadProcessId(hwnd, &mut cpid);
        if cpid != 0 && cpid != ctx.frame_pid {
            ctx.real_pid = cpid;
            return 0; // found real UWP child process!
        }
        1
    }

    fn resolve_real_uwp_pid(hwnd: HWND, frame_pid: u32) -> u32 {
        unsafe {
            let mut ctx = ChildCtx { frame_pid, real_pid: 0 };
            EnumChildWindows(hwnd, Some(enum_child_proc), &mut ctx as *mut ChildCtx as LPARAM);
            if ctx.real_pid != 0 { ctx.real_pid } else { frame_pid }
        }
    }

    fn find_appx_logo_png(exe_path: &str) -> Option<String> {
        let p = std::path::Path::new(exe_path);
        let mut dir = p.parent()?;
        // Walk up to 2 levels looking for AppxManifest.xml or Assets/
        for _ in 0..3 {
            let man = dir.join("AppxManifest.xml");
            if man.exists() {
                if let Ok(xml) = std::fs::read_to_string(&man) {
                    let mut rel = String::new();
                    for pat in [r#"Square44x44Logo=""#, r#"Logo=""#, "<Logo>"] {
                        if let Some(pos) = xml.find(pat) {
                            let rest = &xml[pos + pat.len()..];
                            let end_ch = if pat.starts_with('<') { '<' } else { '"' };
                            if let Some(end) = rest.find(end_ch) {
                                rel = rest[..end].trim().to_string();
                                break;
                            }
                        }
                    }
                    if !rel.is_empty() {
                        let cand = dir.join(rel.replace('/', "\\"));
                        if cand.exists() {
                            return Some(cand.to_string_lossy().to_string());
                        }
                        if let (Some(ldir), Some(stem)) = (cand.parent(), cand.file_stem().and_then(|s| s.to_str())) {
                            if let Ok(rd) = std::fs::read_dir(ldir) {
                                let stem_low = stem.to_lowercase();
                                let mut best: Option<(u64, String)> = None;
                                for ent in rd.flatten() {
                                    let fname = ent.file_name().to_string_lossy().to_lowercase();
                                    if fname.starts_with(&stem_low) && fname.ends_with(".png") && !fname.contains("contrast") {
                                        let sz = ent.metadata().map(|m| m.len()).unwrap_or(0);
                                        if best.as_ref().map(|b| sz > b.0).unwrap_or(true) {
                                            best = Some((sz, ent.path().to_string_lossy().to_string()));
                                        }
                                    }
                                }
                                if let Some((_, path)) = best {
                                    return Some(path);
                                }
                            }
                        }
                    }
                }
                // Fallback: look in Assets/ for any Logo*.png
                let assets = dir.join("Assets");
                if let Ok(rd) = std::fs::read_dir(&assets) {
                    let mut best: Option<(u64, String)> = None;
                    for ent in rd.flatten() {
                        let fname = ent.file_name().to_string_lossy().to_lowercase();
                        if fname.ends_with(".png") && (fname.contains("logo") || fname.contains("icon") || fname.contains("app")) && !fname.contains("splash") && !fname.contains("wide") {
                            let sz = ent.metadata().map(|m| m.len()).unwrap_or(0);
                            if best.as_ref().map(|b| sz > b.0).unwrap_or(true) {
                                best = Some((sz, ent.path().to_string_lossy().to_string()));
                            }
                        }
                    }
                    if let Some((_, path)) = best {
                        return Some(path);
                    }
                }
            }
            if let Some(parent) = dir.parent() {
                dir = parent;
            } else {
                break;
            }
        }
        None
    }

    fn get_exe_path(pid: u32) -> String {
        unsafe {
            let h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, 0, pid);
            if h.is_null() {
                return String::new();
            }
            let mut buf = vec![0u16; 512];
            let mut len = buf.len() as u32;
            let ok = QueryFullProcessImageNameW(h, 0, buf.as_mut_ptr(), &mut len);
            CloseHandle(h);
            if ok != 0 {
                String::from_utf16_lossy(&buf[..len as usize])
            } else {
                String::new()
            }
        }
    }

    pub fn extract_exe_icon_data_uri(exe_path: &str) -> String {
        if exe_path.is_empty() {
            return String::new();
        }
        if let Ok(cache) = icon_cache().lock() {
            if let Some(hit) = cache.get(exe_path) {
                return hit.clone();
            }
        }

        let low = exe_path.to_lowercase();
        if low.contains("windowsapps") || low.contains("systemapps") || low.contains("immersivecontrolpanel") {
            if let Some(png_path) = find_appx_logo_png(exe_path) {
                if let Ok(bytes) = std::fs::read(&png_path) {
                    let uri = format!("data:image/png;base64,{}", B64.encode(&bytes));
                    if let Ok(mut cache) = icon_cache().lock() {
                        if cache.len() < 240 {
                            cache.insert(exe_path.to_string(), uri.clone());
                        }
                    }
                    return uri;
                }
            }
        }
        if low.ends_with(".png") || low.ends_with(".jpg") || low.ends_with(".jpeg") {
            if let Ok(bytes) = std::fs::read(exe_path) {
                let mime = if low.ends_with(".png") { "image/png" } else { "image/jpeg" };
                let uri = format!("data:{};base64,{}", mime, B64.encode(&bytes));
                if let Ok(mut cache) = icon_cache().lock() {
                    if cache.len() < 200 {
                        cache.insert(exe_path.to_string(), uri.clone());
                    }
                }
                return uri;
            }
        }

        let wide = to_wide(exe_path);
        let uri = unsafe {
            let mut sfi: SHFILEINFOW = std::mem::zeroed();
            let got = SHGetFileInfoW(
                wide.as_ptr(),
                0,
                &mut sfi,
                std::mem::size_of::<SHFILEINFOW>() as u32,
                SHGFI_ICON | SHGFI_LARGEICON,
            );
            if got != 0 && !sfi.hIcon.is_null() {
                let res = hicon_to_png_data_uri(sfi.hIcon);
                DestroyIcon(sfi.hIcon);
                res
            } else {
                let mut hicon: HICON = null_mut();
                let count = ExtractIconExW(wide.as_ptr(), 0, &mut hicon, null_mut(), 1);
                if count == 0 || hicon.is_null() {
                    String::new()
                } else {
                    let res = hicon_to_png_data_uri(hicon);
                    DestroyIcon(hicon);
                    res
                }
            }
        };

        if let Ok(mut cache) = icon_cache().lock() {
            if cache.len() < 160 {
                cache.insert(exe_path.to_string(), uri.clone());
            }
        }
        uri
    }

    unsafe fn hicon_to_png_data_uri(hicon: HICON) -> String {
        let mut info: ICONINFO = std::mem::zeroed();
        if GetIconInfo(hicon, &mut info) == 0 {
            return String::new();
        }
        let hbm = info.hbmColor;
        if hbm.is_null() {
            if !info.hbmMask.is_null() {
                DeleteObject(info.hbmMask as *mut _);
            }
            return String::new();
        }

        let mut bmp: BITMAP = std::mem::zeroed();
        GetObjectW(hbm as *mut _, std::mem::size_of::<BITMAP>() as i32, &mut bmp as *mut _ as *mut _);
        let w = bmp.bmWidth.max(1) as u32;
        let h = bmp.bmHeight.max(1) as u32;

        let hdc = CreateCompatibleDC(null_mut());
        let mut bi: BITMAPINFO = std::mem::zeroed();
        bi.bmiHeader.biSize = std::mem::size_of::<BITMAPINFOHEADER>() as u32;
        bi.bmiHeader.biWidth = w as i32;
        bi.bmiHeader.biHeight = -(h as i32);
        bi.bmiHeader.biPlanes = 1;
        bi.bmiHeader.biBitCount = 32;
        bi.bmiHeader.biCompression = BI_RGB;

        let mut bgra = vec![0u8; (w * h * 4) as usize];
        let lines = GetDIBits(hdc, hbm, 0, h, bgra.as_mut_ptr() as *mut _, &mut bi, DIB_RGB_COLORS);
        DeleteDC(hdc);
        DeleteObject(hbm as *mut _);
        if !info.hbmMask.is_null() {
            DeleteObject(info.hbmMask as *mut _);
        }
        if lines == 0 {
            return String::new();
        }

        let mut any_alpha = false;
        for px in bgra.chunks_exact_mut(4) {
            px.swap(0, 2);
            if px[3] > 0 { any_alpha = true; }
        }
        if !any_alpha {
            for px in bgra.chunks_exact_mut(4) {
                if px[0] > 0 || px[1] > 0 || px[2] > 0 { px[3] = 255; }
            }
        }

        if let Some(img) = image::RgbaImage::from_raw(w, h, bgra) {
            let mut png_bytes = Cursor::new(Vec::new());
            if img.write_to(&mut png_bytes, image::ImageFormat::Png).is_ok() {
                return format!("data:image/png;base64,{}", B64.encode(png_bytes.into_inner()));
            }
        }
        String::new()
    }

    struct EnumCtx {
        self_pid: u32,
        fg: HWND,
        by_key: HashMap<String, RunningApp>,
    }

    unsafe extern "system" fn enum_proc(hwnd: HWND, lparam: LPARAM) -> BOOL {
        let ctx = &mut *(lparam as *mut EnumCtx);
        if IsWindowVisible(hwnd) == 0 {
            return 1;
        }
        let ex = GetWindowLongW(hwnd, GWL_EXSTYLE) as u32;
        if (ex & WS_EX_TOOLWINDOW) != 0 {
            return 1;
        }
        let mut cloaked: u32 = 0;
        if DwmGetWindowAttribute(
            hwnd,
            DWMWA_CLOAKED as u32,
            &mut cloaked as *mut _ as *mut _,
            std::mem::size_of::<u32>() as u32,
        ) == 0
            && cloaked != 0
        {
            return 1;
        }
        let mut pid = 0u32;
        GetWindowThreadProcessId(hwnd, &mut pid);
        if pid == 0 || pid == ctx.self_pid {
            return 1;
        }
        let len = GetWindowTextLengthW(hwnd);
        if len <= 0 {
            return 1;
        }
        let mut tbuf = vec![0u16; (len + 1) as usize];
        GetWindowTextW(hwnd, tbuf.as_mut_ptr(), tbuf.len() as i32);
        let title = String::from_utf16_lossy(&tbuf[..len as usize]);
        if title == "Program Manager" || title == "Windows Input Experience" {
            return 1;
        }

        let mut exe = get_exe_path(pid);
        let mut effective_pid = pid;
        if exe.to_lowercase().ends_with("applicationframehost.exe") {
            let real_pid = resolve_real_uwp_pid(hwnd, pid);
            if real_pid != pid {
                let real_exe = get_exe_path(real_pid);
                if !real_exe.is_empty() {
                    exe = real_exe;
                    effective_pid = real_pid;
                }
            }
        }
        let is_frame_host = exe.to_lowercase().ends_with("applicationframehost.exe");
        let mut icon = if is_frame_host { String::new() } else { extract_exe_icon_data_uri(&exe) };
        if icon.is_empty() {
            let mut res_ptr: usize = 0;
            let ok = SendMessageTimeoutW(hwnd, WM_GETICON, ICON_BIG as usize, 0, SMTO_ABORTIFHUNG, 60, &mut res_ptr);
            if ok == 0 || res_ptr == 0 {
                let _ = SendMessageTimeoutW(hwnd, WM_GETICON, ICON_SMALL2 as usize, 0, SMTO_ABORTIFHUNG, 60, &mut res_ptr);
            }
            if res_ptr != 0 {
                icon = hicon_to_png_data_uri(res_ptr as HICON);
            }
        }

        let key = if !exe.is_empty() && !is_frame_host { exe.to_lowercase() } else { format!("uwp:{}", title.to_lowercase()) };
        let active = hwnd == ctx.fg;
        let hwnd_i64 = hwnd as isize as i64;
        let w_item = WindowItem { hwnd: hwnd_i64, title: title.clone(), active };

        if let Some(existing) = ctx.by_key.get_mut(&key) {
            existing.windows.push(w_item);
            if active {
                existing.hwnd = hwnd_i64;
                existing.title = title;
                existing.active = true;
            }
        } else {
            ctx.by_key.insert(
                key,
                RunningApp {
                    hwnd: hwnd_i64,
                    pid: effective_pid,
                    title,
                    exe,
                    icon,
                    active,
                    running: true,
                    pinned: false,
                    windows: vec![w_item],
                },
            );
        }
        1
    }



    pub fn get_windows_accent_hex() -> String {
        let subkey = to_wide(r"Software\Microsoft\Windows\DWM");
        let val_name = to_wide("AccentColor");
        unsafe {
            let mut hkey: HKEY = null_mut();
            if RegOpenKeyExW(HKEY_CURRENT_USER, subkey.as_ptr(), 0, KEY_QUERY_VALUE, &mut hkey) == 0 {
                let mut data: u32 = 0;
                let mut sz: u32 = std::mem::size_of::<u32>() as u32;
                let mut typ: u32 = 0;
                let ok = RegQueryValueExW(
                    hkey,
                    val_name.as_ptr(),
                    null_mut(),
                    &mut typ,
                    &mut data as *mut u32 as *mut u8,
                    &mut sz,
                );
                RegCloseKey(hkey);
                if ok == 0 && data != 0 {
                    // DWM AccentColor is stored as 0xAABBGGRR
                    let r = (data & 0xFF) as u8;
                    let g = ((data >> 8) & 0xFF) as u8;
                    let b = ((data >> 16) & 0xFF) as u8;
                    return format!("#{:02x}{:02x}{:02x}", r, g, b);
                }
            }
        }
        "#3b82f6".into()
    }

    unsafe fn find_desktop_owner_hwnd() -> HWND {
        let progman = FindWindowW(to_wide("Progman").as_ptr(), null());
        let def_view = to_wide("SHELLDLL_DefView");
        if !progman.is_null() && !FindWindowExW(progman, null_mut(), def_view.as_ptr(), null()).is_null() {
            return progman;
        }
        let worker_cls = to_wide("WorkerW");
        let mut prev: HWND = null_mut();
        loop {
            let ww = FindWindowExW(null_mut(), prev, worker_cls.as_ptr(), null());
            if ww.is_null() { break; }
            if !FindWindowExW(ww, null_mut(), def_view.as_ptr(), null()).is_null() {
                return ww;
            }
            prev = ww;
        }
        progman
    }

    pub fn pin_window_to_desktop(hwnd_val: i64, pinned: bool) {
        if hwnd_val == 0 { return; }
        unsafe {
            let hwnd = hwnd_val as isize as HWND;
            if pinned {
                let owner = find_desktop_owner_hwnd();
                if !owner.is_null() {
                    SetWindowLongPtrW(hwnd, GWLP_HWNDPARENT, owner as isize);
                }
                if IsIconic(hwnd) != 0 {
                    ShowWindow(hwnd, 4); // SW_SHOWNOACTIVATE
                }
                let hwnd_bottom = 1isize as HWND;
                SetWindowPos(
                    hwnd,
                    hwnd_bottom,
                    0, 0, 0, 0,
                    SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW,
                );
            } else {
                SetWindowLongPtrW(hwnd, GWLP_HWNDPARENT, 0);
            }
        }
    }

    pub fn start_global_hotkey_listener<F>(on_hotkey: F)
    where
        F: Fn(i32) + Send + 'static,
    {
        std::thread::spawn(move || unsafe {
            const MOD_ALT: u32 = 0x0001;
            const MOD_SHIFT: u32 = 0x0004;
            const MOD_NOREPEAT: u32 = 0x4000;
            let _ = RegisterHotKey(null_mut(), 1, MOD_ALT | MOD_NOREPEAT, 0x20);
            let _ = RegisterHotKey(null_mut(), 2, MOD_ALT | MOD_NOREPEAT, 0x4E);
            let _ = RegisterHotKey(null_mut(), 3, MOD_ALT | MOD_SHIFT | MOD_NOREPEAT, 0x4F);
            // ID 4: Alt+Shift+W -> Lock / Unlock Desktop Widgets
            let _ = RegisterHotKey(null_mut(), 4, MOD_ALT | MOD_SHIFT | MOD_NOREPEAT, 0x57);

            let mut msg: MSG = std::mem::zeroed();
            while GetMessageW(&mut msg, null_mut(), 0, 0) > 0 {
                if msg.message == WM_HOTKEY {
                    on_hotkey(msg.wParam as i32);
                }
            }
        });
    }

    pub fn list_running_apps() -> Vec<RunningApp> {
        unsafe {
            let mut ctx = EnumCtx {
                self_pid: GetCurrentProcessId(),
                fg: GetForegroundWindow(),
                by_key: HashMap::new(),
            };
            EnumWindows(Some(enum_proc), &mut ctx as *mut EnumCtx as LPARAM);
            let mut apps: Vec<RunningApp> = ctx.by_key.into_values().collect();
            apps.sort_by(|a, b| a.title.to_lowercase().cmp(&b.title.to_lowercase()));
            apps
        }
    }
}

#[cfg(not(windows))]
mod imp {
    use super::*;
    pub fn get_wallpaper_path() -> String { String::new() }
    pub fn get_battery_status() -> BatteryStatus { BatteryStatus { percent: 100, charging: true, remaining_mins: -1 } }
    pub fn get_desktop_state() -> DesktopState { DesktopState { cursor_x: 0, cursor_y: 0, screen_w: 1920, screen_h: 1080, fg_maximized: false, fg_fullscreen: false, on_desktop: true } }
    pub fn send_vk(_: u8) {}
    pub fn sample_cursor_pixel() -> PixelColor { PixelColor { hex: "#F27A2E".into(), r: 242, g: 122, b: 46, x: 0, y: 0 } }
    pub fn capture_window_thumbnail(_: i64) -> String { String::new() }
    pub fn paste_into_last_window() {}
    pub fn send_win_key(_: Option<u8>) {}
    pub fn send_win_alt_key(_: u8) {}
    pub fn get_foreground_app_name() -> String { "Finder".into() }
    pub fn stage_minimize_others() {}
    pub fn set_native_taskbar_visible(_: bool) {}
    pub fn enforce_native_taskbar_hidden() {}
    pub fn focus_window(_: i64) {}
    pub fn toggle_focus_window(_: i64) {}
    pub fn minimize_window(_: i64) {}
    pub fn close_window(_: i64) {}
    pub fn set_coffee_mode(_: bool) {}
    pub fn set_startup_registry(_: bool) {}
    pub fn extract_exe_icon_data_uri(_: &str) -> String { String::new() }
    pub fn start_global_hotkey_listener<F: Fn(i32) + Send + 'static>(_: F) {}
    pub fn get_windows_accent_hex() -> String { "#3b82f6".into() }
    pub fn pin_window_to_desktop(_: i64, _: bool) {}
    pub fn list_running_apps() -> Vec<RunningApp> { vec![] }
}

pub use imp::*;
