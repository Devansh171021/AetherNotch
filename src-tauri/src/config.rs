use serde::{Deserialize, Serialize};
use std::fs;
use std::path::PathBuf;

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct WidgetPlacement {
    pub id: String,
    pub left: f64,
    pub top: f64,
    pub width: f64,
    pub height: f64,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct AppConfig {
    // Core Modules
    pub enable_notch: bool,
    pub enable_taskbar: bool,
    pub launch_at_startup: bool,

    // General & Location Weather
    pub time_format: String,
    pub temp_unit: String,
    pub weather_city_override: String,
    pub hover_open_delay_ms: u64,
    pub close_delay_ms: u64,

    // Notch Visibility & Style
    pub visibility_mode: String,
    pub maximized_behavior: String,
    pub notch_style: String,
    pub notch_shape: String,
    pub notch_size_percent: u32,
    pub opens_on: String,
    pub hide_on_fullscreen: bool,
    pub show_events_over_apps: bool,
    pub scroll_switches_tabs: bool,

    // Cozy Cat Pet & Eyes
    pub enable_cat_pet: bool,
    pub enable_eyes: bool,
    pub eyes_style: String,

    // Closed State
    pub show_closed_time: bool,
    pub show_closed_date: bool,
    pub show_closed_battery: bool,

    // Edge Light
    pub edge_light_enabled: bool,
    pub edge_light_style: String,
    pub edge_light_color: String,
    pub edge_light_intensity: u32,
    pub edge_light_speed: String,
    pub edge_light_when: String,

    // Appearance & Wallpaper-Adaptive
    pub theme_preset: String,
    pub auto_wallpaper_accent: bool,
    pub auto_wallpaper_mode: bool,
    pub closed_opacity: u32,
    pub outline_enabled: bool,
    pub outline_width: u32,
    pub shadow_depth: String,

    // Island Bottom Dock Modules
    pub enabled_modules: Vec<String>,

    // Taskbar Dock (Expanded Customization Options)
    pub taskbar_style: String,        // islands | dock | full
    pub taskbar_visibility: String,   // smart | autohide | always
    pub taskbar_alignment: String,    // center | left
    pub taskbar_hover_effect: String, // magnify | subtle | off
    pub taskbar_edge: String,         // bottom | top
    pub taskbar_icon_size: u32,
    pub taskbar_corner_radius: u32,
    pub taskbar_opacity: u32,
    pub hide_native_taskbar: bool,
    pub sync_windows_pinned: bool,
    pub show_taskbar_start: bool,
    pub show_taskbar_tray: bool,
    pub pinned_app_paths: Vec<String>,

    // Desktop Widgets Studio
    pub widgets_locked: bool,
    pub active_widgets: Vec<WidgetPlacement>,
}

impl Default for AppConfig {
    fn default() -> Self {
        Self {
            enable_notch: true,
            enable_taskbar: false,
            launch_at_startup: false,
            time_format: "12h".into(),
            temp_unit: "c".into(),
            weather_city_override: String::new(),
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
            taskbar_style: "islands".into(),
            taskbar_visibility: "always".into(),
            taskbar_alignment: "center".into(),
            taskbar_hover_effect: "magnify".into(),
            taskbar_edge: "bottom".into(),
            taskbar_icon_size: 34,
            taskbar_corner_radius: 18,
            taskbar_opacity: 94,
            hide_native_taskbar: false,
            sync_windows_pinned: true,
            show_taskbar_start: true,
            show_taskbar_tray: true,
            pinned_app_paths: vec![],
            widgets_locked: false,
            active_widgets: vec![],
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
