import sys, os
sys.path.insert(0, os.path.abspath(os.path.join(os.path.dirname(__file__), "../../../sdk/python")))
import aether_sdk

app = aether_sdk.Plugin()

@app.on("hello")
def on_hello(_msg):
    app.tile({
        "type": "row",
        "children": [
            {"type": "icon", "name": "cpu", "color": "accent"},
            {"type": "text", "value": "AetherNotch Ready", "color": "text"}
        ]
    })

if __name__ == "__main__":
    app.run()
