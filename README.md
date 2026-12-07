# AetherNotch v5.0.0 (Tauri v2)

A 100% free, local-first, zero-account, MIT open-source Windows 10/11 desktop suite built with **Tauri v2 (Rust + Native DirectComposition Transparent WebView2)**.

## Milestone 1 Highlights
- **Obsidian Glass Dynamic Island:** Animated `conic-gradient` Edge Light (`Comet`, `Twin`, `Breathe`), cursor-tracking Cozy Cat Eyes (`Amber Cat`, `Classic`, `Bubble`, `Jade`), Vayr-style Bottom Icon Dock + scroll-wheel tab cycling, and 8 integrated modules (*Home*, *System*, *Timers*, *Clipboard*, *File Shelf*, *Weather*, *Units Converter*, *Notes & Coffee*).
- **3-Pill Obsidian Taskbar Dock:** Left Pill (**Windows Start** + **Search**), Center Pill (**Windows App Icons Only** with process grouping, hover magnification, and right-click Pin/Minimize/Close), Right Pill (**Quick Settings**, **Battery**, **Clock/Date**, and **Windows Notification Center** `Win+N`), plus **Always Show / Smart Dodge / Auto-Hide on Hover**.
- **8 Design Themes + Live Wallpaper-Adaptive Auto-Theming:** Instant theme switching (*Ember Cat*, *Pure Black*, *Liquid Glass*, *Vivid*, *Rosé*, *Lavender*, *Sakura*, *Silver Light*) plus automatic accent & Dark/Light glass matching to your active Windows wallpaper.
- **Frameless Vayr-Style Settings:** Custom drag titlebar, `Ctrl+K` live search, `Resting` / `Open` preview stage, and visual wireframe cards.

## Local Development (3-Second Hot Reload)
```powershell
npm install
npm run dev
```

## Build Windows Installer
```powershell
npm run build
```
Output NSIS installer: `src-tauri/target/release/bundle/nsis/AetherNotch_5.0.0_x64-setup.exe`
