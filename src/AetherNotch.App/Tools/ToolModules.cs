namespace AetherNotch.App.Tools;

// Modular tool contracts ready for incremental implementation in v0.1 -> v0.2
public interface INotchTool
{
    string Id { get; }
    string DisplayName { get; }
    void Activate();
}

public sealed class ColorPickerTool : INotchTool
{
    public string Id => "color-picker";
    public string DisplayName => "Zoom-Loupe Color Picker (HEX/RGB/HSL/OKLCH)";
    public void Activate() { /* Launch fullscreen zoom-loupe overlay */ }
}

public sealed class DrawOnScreenTool : INotchTool
{
    public string Id => "draw-on-screen";
    public string DisplayName => "Draw on Screen (Pen/Highlighter/Eraser)";
    public void Activate() { /* Launch transparent multi-monitor ink overlay */ }
}

public sealed class OcrCaptureTool : INotchTool
{
    public string Id => "ocr-capture";
    public string DisplayName => "Screenshot Markup & Windows.Media.Ocr";
    public void Activate() { /* Freeze monitors -> crop -> Windows.Media.Ocr.OcrEngine */ }
}

public sealed class VoiceMemoTool : INotchTool
{
    public string Id => "voice-memo";
    public string DisplayName => "Voice Memo Recorder + Live Waveform";
    public void Activate() { /* Capture WAV via WASAPI & render live waveform in pill */ }
}
