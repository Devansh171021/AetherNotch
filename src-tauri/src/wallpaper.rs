use serde::Serialize;

#[derive(Debug, Clone, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct WallpaperInfo {
    pub path: String,
    pub accent_hex: String,
    pub is_light: bool,
    pub win_accent_hex: String,
}

impl Default for WallpaperInfo {
    fn default() -> Self {
        Self {
            path: String::new(),
            accent_hex: "#f27a2e".into(),
            is_light: false,
            win_accent_hex: crate::win32::get_windows_accent_hex(),
        }
    }
}

pub fn sample_active_wallpaper() -> WallpaperInfo {
    let path = crate::win32::get_wallpaper_path();
    if path.is_empty() {
        return WallpaperInfo::default();
    }
    let img = match image::open(&path) {
        Ok(i) => i.thumbnail(64, 64).to_rgb8(),
        Err(_) => return WallpaperInfo { path, ..Default::default() },
    };

    let mut r_sum: u64 = 0;
    let mut g_sum: u64 = 0;
    let mut b_sum: u64 = 0;
    let mut sat_r: u64 = 0;
    let mut sat_g: u64 = 0;
    let mut sat_b: u64 = 0;
    let mut sat_count: u64 = 0;
    let mut total: u64 = 0;

    for p in img.pixels() {
        let [r, g, b] = p.0;
        r_sum += r as u64;
        g_sum += g as u64;
        b_sum += b as u64;
        total += 1;

        let max = r.max(g).max(b);
        let min = r.min(g).min(b);
        let delta = max - min;
        if delta > 36 && max > 48 {
            sat_r += r as u64;
            sat_g += g as u64;
            sat_b += b as u64;
            sat_count += 1;
        }
    }

    if total == 0 {
        return WallpaperInfo { path, ..Default::default() };
    }

    let avg_r = (r_sum / total) as f32;
    let avg_g = (g_sum / total) as f32;
    let avg_b = (b_sum / total) as f32;
    let luma = 0.299 * avg_r + 0.587 * avg_g + 0.114 * avg_b;
    let is_light = luma > 165.0;

    let (ar, ag, ab) = if sat_count > 12 {
        (
            (sat_r / sat_count) as u8,
            (sat_g / sat_count) as u8,
            (sat_b / sat_count) as u8,
        )
    } else {
        (242, 122, 46)
    };

    WallpaperInfo {
        path,
        accent_hex: format!("#{:02x}{:02x}{:02x}", ar, ag, ab),
        is_light,
        win_accent_hex: crate::win32::get_windows_accent_hex(),
    }
}
