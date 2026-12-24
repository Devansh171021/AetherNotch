"""Zero-dependency Python SDK for AetherNotch stdio JSON plugins."""
import json
import os
import sys

class Plugin:
    def __init__(self):
        self.plugin_id = os.environ.get("AETHER_PLUGIN_ID", "unknown")
        self.handlers = {}

    def emit(self, payload: dict):
        sys.stdout.write(json.dumps(payload, ensure_ascii=False) + "\n")
        sys.stdout.flush()

    def tile(self, view: dict):
        self.emit({"type": "tile", "view": view})

    def page(self, view: dict):
        self.emit({"type": "page", "view": view})

    def badge_ring(self, value: float, color: str = "accent"):
        self.emit({"type": "badge", "kind": "ring", "value": max(0.0, min(1.0, value)), "color": color})

    def on(self, event_id: str):
        def decorator(fn):
            self.handlers[event_id] = fn
            return fn
        return decorator

    def run(self):
        for raw in sys.stdin:
            raw = raw.strip()
            if not raw:
                continue
            try:
                msg = json.loads(raw)
            except Exception:
                continue
            kind = msg.get("type")
            if kind == "shutdown":
                break
            cb = self.handlers.get(msg.get("id") or kind)
            if cb:
                cb(msg)
