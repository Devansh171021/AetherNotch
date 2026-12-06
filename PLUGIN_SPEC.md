# AetherNotch Plugin Specification (v1)

AetherNotch plugins run in **isolated OS processes** and communicate with the host via **newline-delimited UTF-8 JSON over `stdin` / `stdout`**. Any language (Python, Node.js, PowerShell, Rust, Go, C#) is supported.

## 1. Manifest (`plugin.toml`)

```toml
id = "hello-system"
name = "Hello System"
version = "1.0.0"
author = "Devansh"
description = "Displays live host stats and quick actions"
icon = "cpu"
size = "wide"              # "small" (44x44) | "wide" (104x36) | "large" (104x104)
mode = "live"              # "live" (persistent) | "poll" (interval)
interval = 30              # seconds (poll mode only)
run = ["python", "main.py"]
hotkey = "ctrl+alt+KeyY"   # optional global hotkey
accepts_files = false      # optional drag-and-drop file support
placements = ["notch"]     # "notch", "taskbar", or "widget"
permissions = ["system"]   # explicit: "network", "clipboard", "files", "system", "audio"
requires = []              # optional Python pip packages installed in isolated venv
```

## 2. Host -> Plugin Messages (`stdin`)
- `{"type": "hello", "protocol": 1, "plugin_id": "...", "data_dir": "...", "theme": {"dark": true, "accent": "#38BDF8"}}`
- `{"type": "tile_click"}` / `{"type": "page_open"}` / `{"type": "page_close"}`
- `{"type": "event", "id": "btn_refresh", "kind": "click", "value": null}`
- `{"type": "hotkey"}` / `{"type": "files", "paths": ["C:\\..."]}`
- `{"type": "theme", "dark": true, "accent": "#38BDF8"}`
- `{"type": "shutdown"}`

## 3. Plugin -> Host Messages (`stdout`)
- `{"type": "tile", "view": { ... }}` — Declarative UI tree for the Bento tile
- `{"type": "page", "view": { ... }}` — Expanded plugin page UI tree
- `{"type": "badge", "kind": "ring"|"glyph"|"pulse", "value": 0.75, "color": "accent"}`
- `{"type": "show"}` — Pops open and pins the island on this plugin's page
- `{"type": "copy", "text": "..."}` *(requires `clipboard` permission)*
- `{"type": "open", "target": "https://..."}` *(requires `files` or `network` permission)*
- `{"type": "log", "level": "info", "message": "..."}`

## 4. Declarative UI Components
`row`, `col`, `stack`, `card`, `spacer`, `divider`, `text`, `icon`, `image`, `progress`, `ring`, `sparkline`, `list`, `canvas`, `button`, `toggle`, `slider`, `input`, `chips`.

## 5. Submitting to the Open Registry
Fork this repo, add your plugin entry to `registry/registry.json`, and open a Pull Request. No account or paywall required.
