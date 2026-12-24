# AetherNotch Architecture

## High-Level Module Map

```
AetherNotch.sln
├── src/AetherNotch.App/
│   ├── Core/
│   │   ├── WindowStateMonitor.cs      # Maximized-window compact notch, desktop expand, fullscreen hide
│   │   ├── WallpaperAccentService.cs  # Samples dominant vibrant accent color from desktop wallpaper
│   │   ├── ThemeManager.cs            # 8 curated presets + Custom Hex + Wallpaper-Adaptive mode
│   │   ├── GlobalHotkeyManager.cs     # RegisterHotKey dispatcher for hub, launcher, and screen tools
│   │   ├── MediaService.cs            # Native WinRT SMTC (title, artist, album art, controls, LRCLIB)
│   │   ├── AudioMixerService.cs       # Core Audio master volume, per-app sessions, output switching
│   │   └── SystemServices.cs          # Coffee stay-awake, Privacy dots, Clipboard, USB/Caps/Battery
│   ├── Plugins/
│   │   ├── PluginManifest.cs          # plugin.toml parser + explicit permission declarations
│   │   └── PluginHost.cs              # Process-isolated stdio JSON IPC (live & poll modes)
│   ├── Tools/
│   │   ├── ColorPickerTool.cs         # Zoom-loupe screen eyedropper (HEX/RGB/HSL/OKLCH)
│   │   ├── DrawOverlayWindow.cs       # Multi-monitor Pen / Highlighter / Eraser canvas
│   │   ├── OcrCaptureTool.cs          # Screen freeze + region snip + Windows.Media.Ocr
│   │   ├── VoiceMemoService.cs        # Local WAV recording + live amplitude waveform
│   │   ├── FocusTimerService.cs       # Pomodoro countdown + stopwatch + collapsed pill ring
│   │   ├── FileShelfService.cs        # Drag-and-drop temporary file parking
│   │   └── NotesService.cs            # Auto-saved local Markdown notes
│   └── UI/
│       ├── NotchWindow.xaml(.cs)      # Main pill/notch + Glass Bento-Grid Command Hub
│       ├── TaskbarWindow.xaml(.cs)    # Optional fully customizable replacement taskbar
│       ├── LauncherWindow.xaml(.cs)   # Alt+Space fuzzy search + math/unit converter
│       └── DesktopWidgetHost.cs       # Wallpaper-layer widget host (behind desktop windows)
├── sdk/python/aether_sdk.py           # Zero-dependency Python plugin SDK
├── examples/plugins/hello-system/     # Working sample Python plugin
├── registry/registry.json             # Open GitHub PR-based plugin registry
├── winget/AetherNotch.yaml            # Winget package manifest template
└── .github/workflows/release.yml      # Automated GitHub Releases + SHA256 + Winget CI
```

## Notch State Machine
1. **Alert / Volume Banner** (highest transient priority, auto-reverts after configured ms)
2. **Expanded Bento Hub** (active when pinned via `Ctrl+Alt+N`, hovered, or on Desktop with `ExpandOnDesktop` enabled)
3. **Compact Maximized Notch** (slides flush to `y = 0` in user's chosen notch shape when any primary-monitor window is maximized)
4. **Idle Pill** (floating or border-merged pill showing clock, active track, or timer ring + privacy dots)
5. **Hidden** (automatic during D3D fullscreen games/videos or manual toggle)

## Taskbar Customization Model
`TaskbarConfig` exposes full layout & visual controls without touching Windows system binaries:
- `Mode`: `Islands` | `Dock` | `Full`
- `Edge`: `Bottom` | `Top` | `Left` | `Right`
- `Height`, `CornerRadius`, `HorizontalMargin`, `EdgeOffset`, `IconSize`, `IconSpacing`
- `Backdrop`: `Acrylic` | `Mica` | `Solid`, `Opacity` (`30–100`), `ShowBorder`, `UseWallpaperAccent`
- `AutoHideOnMaximized`, `AutoHideOnFullscreen`, `HideNativeWindowsTaskbar` (reversible instantly on exit)
