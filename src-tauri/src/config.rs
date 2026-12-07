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

    // General (Fenn Parity)
    pub notch_position: i32, // -100 (Left) .. 0 (Center) .. 100 (Right)
    pub monitor_mode: String, // primary | secondary | cursor
    pub auto_hide_notch: bool,
    pub scroll_to_tuck: bool,
    pub keep_windows_below: bool,
    pub music_in_closed_notch: bool,
    pub hide_on_fullscreen: bool,
    pub always_on_top: bool,
    pub time_format: String,
    pub temp_unit: String,
    pub weather_city_override: String,
    pub hover_open_delay_ms: u64,
    pub close_delay_ms: u64,

    // Appearance (Fenn Parity)
    pub theme_mode: String,          // auto | dark | light
    pub accent_source: String,       // wallpaper | windows | custom
    pub custom_accent_hex: String,
    pub notch_shape: String,         // pill | notch
    pub notch_size_percent: u32,     // 75..130
    pub black_notch: bool,           // Pure black cutout when closed
    pub material_mode: String,       // glass | solid
    pub tint_hex: String,            // "" (none) or hex
    pub glass_opacity: u32,          // 35..100
    pub film_grain: u32,             // 0..100
    pub grain_size: String,          // fine | medium | coarse
    pub border_opacity: u32,         // 0..100
    pub glow_enabled: bool,

    // Cozy Cat, Eyes & Edge Light
    pub visibility_mode: String,
    pub maximized_behavior: String,
    pub notch_style: String,
    pub show_closed_time: bool,
    pub show_closed_date: bool,
    pub show_closed_battery: bool,
    pub shadow_depth: String,     // always | smart | minimal | hidden
    pub opens_on: String,            // hover | click
    pub show_events_over_apps: bool,
    pub scroll_switches_tabs: bool,
    pub enable_cat_pet: bool,
    pub enable_eyes: bool,
    pub eyes_style: String,
    pub edge_light_enabled: bool,
    pub edge_light_style: String,
    pub edge_light_color: String,
    pub edge_light_intensity: u32,
    pub edge_light_speed: String,
    pub edge_light_when: String,

    // Modules
    pub enabled_modules: Vec<String>,

    // Taskbar (Fenn Parity)
    pub taskbar_style: String,        // classic | compact | floating | islands | full
    pub taskbar_alignment: String,    // center | left
    pub taskbar_start_mode: String,   // aether | windows
    pub taskbar_search_mode: String,  // aether | windows
    pub taskbar_qs_mode: String,      // aether | windows
    pub taskbar_clock_mode: String,   // aether | windows
    pub taskbar_visibility: String,   // smart | autohide | always
    pub show_desktop_corner: bool,
    pub hide_native_taskbar: bool,
    pub sync_windows_pinned: bool,
    pub taskbar_hover_effect: String,
    pub taskbar_edge: String,
    pub taskbar_icon_size: u32,
    pub taskbar_corner_radius: u32,
    pub taskbar_opacity: u32,
    pub pinned_app_paths: Vec<String>,

    // Widgets
    pub widgets_locked: bool,
    pub active_widgets: Vec<WidgetPlacement>,
}

impl Default for AppConfig {
    fn default() -> Self {
        Self {
            enable_notch: true,
            enable_taskbar: false,
            launch_at_startup: false,
            notch_position: 0,
            monitor_mode: "primary".into(),
            auto_hide_notch: false,
            scroll_to_tuck: true,
            keep_windows_below: false,
            music_in_closed_notch: true,
            hide_on_fullscreen: true,
            always_on_top: true,
            time_format: "12h".into(),
            temp_unit: "c".into(),
            weather_city_override: String::new(),
            hover_open_delay_ms: 90,
            close_delay_ms: 260,
            theme_mode: "dark".into(),
            accent_source: "custom".into(),
            custom_accent_hex: "#e11d48".into(),
            notch_shape: "notch".into(),
            notch_size_percent: 100,
            black_notch: false,
            material_mode: "glass".into(),
            tint_hex: String::new(),
            glass_opacity: 78,
            film_grain: 25,
            grain_size: "fine".into(),
            border_opacity: 50,
            glow_enabled: true,
            visibility_mode: "smart".into(),
            maximized_behavior: "mini".into(),
            notch_style: "notch".into(),
            show_closed_time: true,
            show_closed_date: false,
            show_closed_battery: true,
            shadow_depth: "medium".into(),
            opens_on: "hover".into(),
            show_events_over_apps: true,
            scroll_switches_tabs: true,
            enable_cat_pet: true,
            enable_eyes: false,
            eyes_style: "amber".into(),
            edge_light_enabled: true,
            edge_light_style: "comet".into(),
            edge_light_color: "#e11d48".into(),
            edge_light_intensity: 80,
            edge_light_speed: "normal".into(),
            edge_light_when: "events".into(),
            enabled_modules: vec![
                "home".into(), "system".into(), "media".into(), "timers".into(),
                "clipboard".into(), "files".into(), "weather".into(), "units".into(), "notes".into(),
            ],
            taskbar_style: "floating".into(),
            taskbar_alignment: "center".into(),
            taskbar_start_mode: "aether".into(),
            taskbar_search_mode: "aether".into(),
            taskbar_qs_mode: "aether".into(),
            taskbar_clock_mode: "aether".into(),
            taskbar_visibility: "always".into(),
            show_desktop_corner: true,
            hide_native_taskbar: false,
            sync_windows_pinned: true,
            taskbar_hover_effect: "magnify".into(),
            taskbar_edge: "bottom".into(),
            taskbar_icon_size: 34,
            taskbar_corner_radius: 18,
            taskbar_opacity: 88,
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
        dir.push("config-v53.json");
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
