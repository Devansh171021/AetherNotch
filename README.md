# AetherNotch

> **100% local, zero-account, open-source Dynamic Island, Customizable Taskbar, Desktop Widgets, and Plugin Hub for Windows 10 & 11.**

Built with **C# (.NET 9) + WPF + Native WinRT** for native glass aesthetics, hardware-accelerated animations, zero paywalls, and full extensibility.

## Highlights

### Smart Notch & Bento Hub
- **Maximized-Window Compact Notch:** Automatically slides flush to the top edge and shrinks into your chosen notch style (**macOS Notch**, **Ultra-Slim Bar**, **Angled Trapezoid**, or **Mini Pill**) whenever a window is maximized so it never blocks browser tabs or titlebars.
- **Desktop Auto-Expand:** Smoothly expands into the full Glass Bento Hub whenever you return to the desktop.
- **Wallpaper-Adaptive Accent + 8 Curated Themes:** Automatically samples your Windows wallpaper accent color or switches between Obsidian, Graphite, Slate, Nord, Evergreen, Espresso, Plum, Porcelain, and Custom Hex.
- **Global Pin & Hide Hotkeys:** `Ctrl+Alt+N` pins the Bento Hub open; `Alt+Space` summons the Universal Search & Math/Unit Launcher.

### Built-In Tools (Zero Pro Locks)
- **SMTC Media Player:** Live track title, artist, album art, playback controls, and synced lyrics (LRCLIB).
- **Per-App Audio Mixer & Output Switcher:** Control master volume, per-application volumes, and switch output devices directly from the island.
- **Circular Timer Ring & Stopwatch:** Pomodoro/Focus countdown mirrored as a subtle ring in the collapsed pill.
- **Zoom-Loupe Color Picker (`Ctrl+Alt+P`):** Magnifying loupe copying `HEX`, `RGB`, `HSL`, and `OKLCH`.
- **Draw on Screen (`Ctrl+Alt+D`):** Pen, highlighter, and eraser overlay across all monitors.
- **Screenshot Markup & Windows OCR (`Ctrl+Alt+S` / `Ctrl+Alt+T`):** Instant screen snip and offline text extraction via `Windows.Media.Ocr`.
- **Clipboard History & Markdown Notes:** In-memory clipboard history (skips private formats) and auto-saved local Markdown notes.
- **Coffee (`Ctrl+Alt+C`), Voice Memo (`Ctrl+Alt+R`), & Drag-and-Drop File Shelf.**
- **Privacy & System Alerts:** Pulsing orange mic / green camera dots (`CapabilityAccessManager`), plus pop-up banners for USB devices, Caps/Num Lock, and battery/charging.

### Fully Customizable Replacement Taskbar (Optional)
- **3 Layout Modes:** `Islands` (floating glass pills), `Dock` (centered floating dock), or `Full` (edge-to-edge bar).
- **Full Visual & Behavioral Customization:** Edge placement (`Bottom`, `Top`, `Left`, `Right`), custom height, corner radius, floating margins, glass opacity/blur, icon size, spacing, accent tint, auto-hide in fullscreen/maximized windows, and 1-click toggle back to the native Windows taskbar.

### Open Plugin Engine & Desktop Widgets
- **Language-Agnostic Stdio JSON Plugins:** Write plugins in Python, Node.js, PowerShell, Rust, or Go using `plugin.toml` + newline-delimited JSON over `stdin`/`stdout` (see `PLUGIN_SPEC.md`).
- **Explicit Permissions:** Plugins must declare `permissions = ["network", "clipboard", "files", "system"]` in `plugin.toml` before installation.
- **GitHub PR-Based Registry:** Community plugins are submitted via Pull Request to `registry/registry.json`—no account required.
- **Desktop Wallpaper-Layer Widgets:** Animated, audio-reactive, and scripted widgets pinned cleanly to your desktop layer.

## Quick Start (Build from Source)

### Prerequisites
- Windows 10 (2004+) or Windows 11 (x64)
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)

### Run Locally
```powershell
dotnet build AetherNotch.sln
dotnet run --project src/AetherNotch.App/AetherNotch.App.csproj
```

### Publish Single-File Release
```powershell
dotnet publish src/AetherNotch.App/AetherNotch.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

## Roadmap
- **v0.1 (Scaffold & Core):** Glass Bento Hub, Maximized-Window Compact Notch, Wallpaper Accent, SMTC Media, Core Audio Mixer, Coffee, Privacy Dots, Stdio JSON Plugin Host, Customizable Taskbar shell, and `Alt+Space` Launcher.
- **v0.2 (Screen & Productivity Tools):** Zoom-loupe Color Picker (`HEX`/`RGB`/`HSL`/`OKLCH`), Draw on Screen (Pen/Highlighter/Eraser), Windows OCR Text Extractor, Voice Memo waveform, and Markdown Notes.
- **v0.3 (Widgets & Ecosystem):** Wallpaper-layer audio-reactive Desktop Widgets, full Taskbar live window thumbnails, and public GitHub PR Plugin Registry + Winget release.
