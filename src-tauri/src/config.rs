use serde::{Deserialize, Serialize};
use std::fs;
use std::path::PathBuf;

fn default_true() -> bool { true }
fn default_scale() -> f64 { 1.0 }
fn default_min_style() -> String { "handle".into() }
fn default_min_w() -> u32 { 76 }
fn default_min_h() -> u32 { 16 }
fn default_mode() -> String { "standard".into() }
fn default_display_mode() -> String { "standard".into() }
fn default_quote_text() -> String { "Stay hungry, stay foolish.".into() }
fn default_quote_author() -> String { "Steve Jobs".into() }
fn default_overview_cards() -> Vec<String> {
    vec![
        "vitals".into(),
        "weather".into(),
        "timer".into(),
        "clipboard".into(),
        "wallpaper".into(),
        "actions".into(),
    ]
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct WidgetPlacement {
    pub id: String,
    pub left: f64,
    pub top: f64,
    pub width: f64,
    pub height: f64,
    #[serde(default = "default_scale")]
    pub scale: f64,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct AppConfig {
    // Core Modules
    pub enable_notch: bool,
    pub enable_taskbar: bool,
    #[serde(default = "default_true")]
    pub enable_menubar: bool,
    pub launch_at_startup: bool,
    #[serde(default = "default_mode")]
    pub active_mode: String,           // standard | creator | gaming | focus | zen
    #[serde(default = "default_display_mode")]
    pub display_mode: String,          // standard | vivid | oled | studio | cinema | night
    #[serde(default = "default_quote_text")]
    pub quote_text: String,
    #[serde(default = "default_quote_author")]
    pub quote_author: String,

    // General
    pub notch_position: i32,
    pub monitor_mode: String,
    pub auto_hide_notch: bool,
    pub minimize_unless_desktop: bool,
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

    // Appearance
    pub theme_mode: String,
    pub accent_source: String,
    pub custom_accent_hex: String,
    pub notch_shape: String,
    pub notch_size_percent: u32,
    pub black_notch: bool,
    pub material_mode: String,
    pub tint_hex: String,
    pub glass_opacity: u32,
    pub film_grain: u32,
    pub grain_size: String,
    pub border_opacity: u32,
    pub glow_enabled: bool,

    // Notch & Edge Light (Vayr)
    pub visibility_mode: String,
    pub maximized_behavior: String,
    pub notch_style: String,
    pub show_closed_time: bool,
    pub show_closed_date: bool,
    pub show_closed_battery: bool,
    pub shadow_depth: String,
    pub opens_on: String,
    pub show_events_over_apps: bool,
    pub scroll_switches_tabs: bool,
    pub enable_cat_pet: bool,
    pub enable_eyes: bool,
    pub eyes_style: String,
    #[serde(default = "default_min_style")]
    pub minimized_style: String,     // handle | eyes | pill | dot
    #[serde(default = "default_min_w")]
    pub minimized_width: u32,        // 48..180
    #[serde(default = "default_min_h")]
    pub minimized_height: u32,       // 10..28
    #[serde(default)]
    pub minimized_show_eyes: bool,
    pub edge_light_enabled: bool,
    pub edge_light_style: String,
    pub edge_light_color: String,
    pub edge_light_intensity: u32,
    pub edge_light_speed: String,
    pub edge_light_when: String,

    // Modules & Customizable Overview Cards
    pub enabled_modules: Vec<String>,
    #[serde(default = "default_overview_cards")]
    pub overview_cards: Vec<String>,

    // Complete Windows 11 Taskbar Settings
    pub taskbar_style: String,         // full | classic | floating | compact | islands
    pub taskbar_alignment: String,     // center | left
    pub taskbar_search_style: String,  // hidden | icon | label | box
    pub taskbar_show_task_view: bool,
    pub taskbar_show_widgets: bool,
    pub taskbar_combine_mode: String,  // always | never
    pub taskbar_show_seconds: bool,
    pub taskbar_show_date: bool,
    pub taskbar_size_preset: String,
    pub taskbar_show_emoji: bool,
    pub taskbar_show_touch_kb: bool,
    pub taskbar_show_badges: bool,
    pub taskbar_smaller_icons: String,
    pub taskbar_dnd: bool,
    #[serde(default = "default_true")]
    pub taskbar_show_previews: bool,
    #[serde(default = "default_true")]
    pub taskbar_show_privacy: bool,
    #[serde(default)]
    pub taskbar_all_monitors: bool,
    pub taskbar_start_mode: String,    // aether | windows
    pub taskbar_search_mode: String,   // aether | windows
    pub taskbar_qs_mode: String,       // aether | windows
    pub taskbar_clock_mode: String,    // aether | windows
    pub taskbar_visibility: String,    // always | smart | autohide
    pub show_desktop_corner: bool,
    pub hide_native_taskbar: bool,
    pub sync_windows_pinned: bool,
    pub taskbar_hover_effect: String,
    pub taskbar_edge: String,
    pub taskbar_icon_size: u32,
    pub taskbar_corner_radius: u32,
    pub taskbar_opacity: u32,
    pub pinned_app_paths: Vec<String>,
    #[serde(default)]
    pub hidden_win_pins: Vec<String>,

    #[serde(default)]
    pub v58_native_bar_migrated: bool,
    #[serde(default = "default_true")]
    pub enable_global_hotkeys: bool,
    #[serde(default)]
    pub installed_plugins: Vec<String>,

    // Widgets
    #[serde(default = "default_true")]
    pub widgets_pin_to_desktop: bool,
    pub widgets_locked: bool,
    pub active_widgets: Vec<WidgetPlacement>,
}

impl Default for AppConfig {
    fn default() -> Self {
        Self {
            enable_notch: false,
            enable_taskbar: true,
            enable_menubar: true,
            launch_at_startup: false,
            active_mode: default_mode(),
            display_mode: default_display_mode(),
            quote_text: default_quote_text(),
            quote_author: default_quote_author(),
            notch_position: 0,
            monitor_mode: "primary".into(),
            auto_hide_notch: false,
            minimize_unless_desktop: false,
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
            theme_mode: "midnight".into(),
            accent_source: "custom".into(),
            custom_accent_hex: "#38bdf8".into(),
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
            minimized_style: default_min_style(),
            minimized_width: default_min_w(),
            minimized_height: default_min_h(),
            minimized_show_eyes: false,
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
            overview_cards: default_overview_cards(),
            taskbar_style: "dock".into(),
            taskbar_alignment: "center".into(),
            taskbar_search_style: "icon".into(),
            taskbar_show_task_view: true,
            taskbar_show_widgets: true,
            taskbar_combine_mode: "always".into(),
            taskbar_show_seconds: false,
            taskbar_show_date: true,
            taskbar_size_preset: "default".into(),
            taskbar_show_emoji: false,
            taskbar_show_touch_kb: false,
            taskbar_show_badges: true,
            taskbar_smaller_icons: "when_full".into(),
            taskbar_dnd: false,
            taskbar_show_previews: true,
            taskbar_show_privacy: true,
            taskbar_all_monitors: false,
            taskbar_start_mode: "aether".into(),
            taskbar_search_mode: "aether".into(),
            taskbar_qs_mode: "aether".into(),
            taskbar_clock_mode: "aether".into(),
            taskbar_visibility: "always".into(),
            show_desktop_corner: true,
            hide_native_taskbar: true,
            sync_windows_pinned: true,
            taskbar_hover_effect: "magnify".into(),
            taskbar_edge: "bottom".into(),
            taskbar_icon_size: 34,
            taskbar_corner_radius: 18,
            taskbar_opacity: 88,
            pinned_app_paths: vec![],
            hidden_win_pins: vec![],
            v58_native_bar_migrated: true,
            enable_global_hotkeys: true,
            installed_plugins: vec![],
            widgets_pin_to_desktop: true,
            widgets_locked: false,
            active_widgets: vec![
                WidgetPlacement {
                    id: "live-dashboard".into(),
                    left: 32.0,
                    top: 56.0,
                    width: 320.0,
                    height: 142.0,
                    scale: 1.0,
                },
                WidgetPlacement {
                    id: "crypto-ticker".into(),
                    left: 32.0,
                    top: 214.0,
                    width: 154.0,
                    height: 152.0,
                    scale: 1.0,
                },
                WidgetPlacement {
                    id: "midnight-clock".into(),
                    left: 198.0,
                    top: 214.0,
                    width: 154.0,
                    height: 152.0,
                    scale: 1.0,
                },
            ],
        }
    }
}

impl AppConfig {
    pub fn config_path() -> PathBuf {
        let mut dir = dirs::config_dir().unwrap_or_else(|| PathBuf::from("."));
        dir.push("AetherNotch");
        dir.push("config-v54.json");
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
            if let Ok(mut cfg) = serde_json::from_str::<AppConfig>(&raw) {
                if !cfg.v58_native_bar_migrated {
                    cfg.taskbar_start_mode = "windows".into();
                    cfg.taskbar_qs_mode = "windows".into();
                    cfg.taskbar_clock_mode = "windows".into();
                    cfg.taskbar_search_mode = "aether".into();
                    cfg.v58_native_bar_migrated = true;
                    cfg.save();
                }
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
