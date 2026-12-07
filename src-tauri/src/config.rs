use serde::{Deserialize, Serialize};
use std::fs;
use std::path::PathBuf;

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct AppConfig {
    // Core Modules
    pub enable_notch: bool,
    pub enable_taskbar: bool,
    pub launch_at_startup: bool,

    // General
    pub time_format: String,     // system | 12h | 24h
    pub temp_unit: String,       // c | f
    pub hover_open_delay_ms: u64,
    pub close_delay_ms: u64,

    // Notch Visibility & Style (Vayr-grade)
    pub visibility_mode: String,     // always | smart | minimal | hidden
    pub maximized_behavior: String,  // arrow | mini
    pub notch_style: String,         // line | notch | island
    pub notch_shape: String,         // default | compact | wide | circular
    pub notch_size_percent: u32,     // 75..130
    pub opens_on: String,            // hover | click
    pub hide_on_fullscreen: bool,
    pub show_events_over_apps: bool,
    pub scroll_switches_tabs: bool,

    // Cozy Cat Pet & Eyes
    pub enable_cat_pet: bool,
    pub enable_eyes: bool,
    pub eyes_style: String, // amber | classic | bubble | jade

    // Closed State
    pub show_closed_time: bool,
    pub show_closed_date: bool,
    pub show_closed_battery: bool,

    // Edge Light
    pub edge_light_enabled: bool,
    pub edge_light_style: String, // comet | twin | breathe
    pub edge_light_color: String,
    pub edge_light_intensity: u32,
    pub edge_light_speed: String, // slow | normal | fast
    pub edge_light_when: String,  // always | events

    // Appearance & Wallpaper-Adaptive
    pub theme_preset: String,        // pureblack | ember | liquid | rose | lavender | sakura | vivid | silver
    pub auto_wallpaper_accent: bool, // Tint accent & edge light from active Windows wallpaper
    pub auto_wallpaper_mode: bool,   // Auto switch Dark/Light glass from wallpaper brightness
    pub closed_opacity: u32,         // 50..100
    pub outline_enabled: bool,
    pub outline_width: u32,          // 1..3
    pub shadow_depth: String,        // none | subtle | medium | deep

    // Island Bottom Dock Modules
    pub enabled_modules: Vec<String>,

    // 3-Pill Obsidian Taskbar Dock
    pub taskbar_visibility: String,   // smart | autohide | always
    pub taskbar_hover_effect: String, // magnify | subtle | off
    pub taskbar_edge: String,         // bottom | top
    pub taskbar_icon_size: u32,       // 28..44
    pub taskbar_corner_radius: u32,   // 8..26
    pub taskbar_opacity: u32,         // 50..100
    pub hide_native_taskbar: bool,
    pub pinned_app_paths: Vec<String>,
}

impl Default for AppConfig {
    fn default() -> Self {
        Self {
            enable_notch: true,
            enable_taskbar: false,
            launch_at_startup: false,
            time_format: "12h".into(),
            temp_unit: "c".into(),
            hover_open_delay_ms: 90,
            close_delay_ms: 260,
            visibility_mode: "smart".into(),
            maximized_behavior: "mini".into(),
            notch_style: "notch".into(),
            notch_shape: "default".into(),
            notch_size_percent: 100,
            opens_on: "hover".into(),
            hide_on_fullscreen: true,
            show_events_over_apps: true,
            scroll_switches_tabs: true,
            enable_cat_pet: true,
            enable_eyes: false,
            eyes_style: "amber".into(),
            show_closed_time: true,
            show_closed_date: false,
            show_closed_battery: true,
            edge_light_enabled: true,
            edge_light_style: "comet".into(),
            edge_light_color: "#f27a2e".into(),
            edge_light_intensity: 80,
            edge_light_speed: "normal".into(),
            edge_light_when: "events".into(),
            theme_preset: "ember".into(),
            auto_wallpaper_accent: false,
            auto_wallpaper_mode: false,
            closed_opacity: 94,
            outline_enabled: true,
            outline_width: 1,
            shadow_depth: "medium".into(),
            enabled_modules: vec![
                "home".into(),
                "system".into(),
                "media".into(),
                "timers".into(),
                "clipboard".into(),
                "files".into(),
                "weather".into(),
                "units".into(),
                "notes".into(),
            ],
            taskbar_visibility: "always".into(),
            taskbar_hover_effect: "magnify".into(),
            taskbar_edge: "bottom".into(),
            taskbar_icon_size: 34,
            taskbar_corner_radius: 18,
            taskbar_opacity: 94,
            hide_native_taskbar: false,
            pinned_app_paths: vec![],
        }
    }
}

impl AppConfig {
    pub fn config_path() -> PathBuf {
        let mut dir = dirs::config_dir().unwrap_or_else(|| PathBuf::from("."));
        dir.push("AetherNotch");
        dir.push("config-v5.json");
        dir
    }

    pub fn notes_path() -> PathBuf {
        let mut dir = dirs::config_dir().unwrap_or_else(|| PathBuf::from("."));
        dir.push("AetherNotch");
        dir.push("notes.md");
        dir
    }

    pub fn load() -> Self {
        let path = Self::config_path();
        if let Ok(raw) = fs::read_to_string(&path) {
            if let Ok(cfg) = serde_json::from_str::<AppConfig>(&raw) {
                return cfg;
            }
        }
        Self::default()
    }

    pub fn save(&self) {
        let path = Self::config_path();
        if let Some(parent) = path.parent() {
            let _ = fs::create_dir_all(parent);
        }
        if let Ok(json) = serde_json::to_string_pretty(self) {
            let _ = fs::write(path, json);
        }
    }
}
