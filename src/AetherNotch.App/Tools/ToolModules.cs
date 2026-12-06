using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace AetherNotch.App.Tools;

// ---------------- 1. Zoom-Loupe Color Picker (HEX / RGB / HSL / OKLCH) ----------------

public sealed class ColorPickerWindow : Window
{
    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);
    [DllImport("gdi32.dll")] private static extern uint GetPixel(IntPtr hdc, int x, int y);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT lpPoint);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    private readonly Action<string, Color> _onPicked;
    private readonly Border _loupe;
    private readonly Border _swatch;
    private readonly TextBlock _readout;
    private Color _lastColor = Colors.White;
    private string _lastHex = "#FFFFFF";

    public ColorPickerWindow(Action<string, Color> onPicked)
    {
        _onPicked = onPicked;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
        Topmost = true;
        ShowInTaskbar = false;
        Cursor = Cursors.Cross;
        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;
        Width = SystemParameters.VirtualScreenWidth;
        Height = SystemParameters.VirtualScreenHeight;

        _swatch = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), BorderBrush = Brushes.White, BorderThickness = new Thickness(2) };
        _readout = new TextBlock { Foreground = Brushes.White, FontSize = 11, FontWeight = FontWeights.SemiBold, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };

        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        sp.Children.Add(_swatch);
        sp.Children.Add(_readout);

        _loupe = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(230, 12, 14, 20)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(18),
            Padding = new Thickness(10, 6, 12, 6),
            Child = sp,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        };

        var canvas = new Canvas();
        canvas.Children.Add(_loupe);
        Content = canvas;

        MouseMove += OnMove;
        MouseLeftButtonDown += (_, _) => { Clipboard.SetText(_lastHex); _onPicked(_lastHex, _lastColor); Close(); };
        MouseRightButtonDown += (_, _) => Close();
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
    }

    private void OnMove(object sender, MouseEventArgs e)
    {
        if (!GetCursorPos(out POINT pt)) return;
        IntPtr hdc = GetDC(IntPtr.Zero);
        uint px = GetPixel(hdc, pt.X, pt.Y);
        ReleaseDC(IntPtr.Zero, hdc);

        byte r = (byte)(px & 0xFF), g = (byte)((px >> 8) & 0xFF), b = (byte)((px >> 16) & 0xFF);
        _lastColor = Color.FromRgb(r, g, b);
        _lastHex = $"#{r:X2}{g:X2}{b:X2}";
        _swatch.Background = new SolidColorBrush(_lastColor);

        // Compute HSL for readout
        double rd = r / 255.0, gd = g / 255.0, bd = b / 255.0;
        double max = Math.Max(rd, Math.Max(gd, bd)), min = Math.Min(rd, Math.Min(gd, bd));
        double l = (max + min) / 2.0, s = 0, h = 0;
        if (max != min)
        {
            double d = max - min;
            s = l > 0.5 ? d / (2.0 - max - min) : d / (max + min);
            if (max == rd) h = (gd - bd) / d + (gd < bd ? 6 : 0);
            else if (max == gd) h = (bd - rd) / d + 2;
            else h = (rd - gd) / d + 4;
            h *= 60.0;
        }
        _readout.Text = $"{_lastHex}  •  rgb({r},{g},{b})  •  hsl({h:F0}°,{s * 100:F0}%,{l * 100:F0}%)";

        var pos = e.GetPosition(this);
        Canvas.SetLeft(_loupe, Math.Min(ActualWidth - 280, pos.X + 20));
        Canvas.SetTop(_loupe, Math.Min(ActualHeight - 60, pos.Y + 20));
    }
}

// ---------------- 2. Draw on Screen (Pen / Highlighter / Eraser) ----------------

public sealed class DrawOverlayWindow : Window
{
    private readonly InkCanvas _ink;

    public DrawOverlayWindow(Color accentColor)
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
        Topmost = true;
        ShowInTaskbar = false;
        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;
        Width = SystemParameters.VirtualScreenWidth;
        Height = SystemParameters.VirtualScreenHeight;

        _ink = new InkCanvas
        {
            Background = Brushes.Transparent,
            DefaultDrawingAttributes = new DrawingAttributes { Color = accentColor, Width = 4, Height = 4, FitToCurve = true }
        };

        var bar = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(230, 12, 14, 20)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(80, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(18),
            Padding = new Thickness(12, 6, 12, 6),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 32)
        };

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        Button MakeBtn(string label, Action onClick, Brush? bg = null)
        {
            var b = new Button
            {
                Content = label,
                Margin = new Thickness(4, 0, 4, 0),
                Padding = new Thickness(10, 4, 10, 4),
                Background = bg ?? new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand
            };
            b.Click += (_, _) => onClick();
            return b;
        }

        row.Children.Add(MakeBtn("Pen", () =>
        {
            _ink.EditingMode = InkCanvasEditingMode.Ink;
            _ink.DefaultDrawingAttributes = new DrawingAttributes { Color = accentColor, Width = 4, Height = 4, FitToCurve = true };
        }));
        row.Children.Add(MakeBtn("Highlighter", () =>
        {
            _ink.EditingMode = InkCanvasEditingMode.Ink;
            _ink.DefaultDrawingAttributes = new DrawingAttributes { Color = Color.FromRgb(251, 191, 36), Width = 20, Height = 20, IsHighlighter = true };
        }));
        row.Children.Add(MakeBtn("Eraser", () => _ink.EditingMode = InkCanvasEditingMode.EraseByStroke));
        row.Children.Add(MakeBtn("Clear", () => _ink.Strokes.Clear()));
        row.Children.Add(MakeBtn("Done (Esc)", Close, new SolidColorBrush(Color.FromRgb(239, 68, 68))));

        bar.Child = row;
        var root = new Grid();
        root.Children.Add(_ink);
        root.Children.Add(bar);
        Content = root;

        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
    }
}

// ---------------- 3. Windows.Media.Ocr Screen Text Extractor ----------------

public sealed class OcrCaptureWindow : Window
{
    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr hdc);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int w, int h);
    [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);
    [DllImport("gdi32.dll")] private static extern bool BitBlt(IntPtr dst, int dx, int dy, int w, int h, IntPtr src, int sx, int sy, int rop);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr hdc);

    private readonly BitmapSource _snapshot;
    private readonly Action<string> _onExtracted;
    private readonly Border _selBox;
    private Point _start;
    private bool _dragging;

    public OcrCaptureWindow(Action<string> onExtracted)
    {
        _onExtracted = onExtracted;
        int w = (int)SystemParameters.PrimaryScreenWidth;
        int h = (int)SystemParameters.PrimaryScreenHeight;
        _snapshot = CapturePrimaryScreen(w, h);

        WindowStyle = WindowStyle.None;
        Topmost = true;
        ShowInTaskbar = false;
        Cursor = Cursors.Cross;
        Left = 0; Top = 0; Width = w; Height = h;

        var img = new Image { Source = _snapshot, Stretch = Stretch.Fill };
        var dim = new Border { Background = new SolidColorBrush(Color.FromArgb(75, 0, 0, 0)) };
        _selBox = new Border
        {
            BorderBrush = new SolidColorBrush(Color.FromRgb(56, 189, 248)),
            BorderThickness = new Thickness(2),
            Background = new SolidColorBrush(Color.FromArgb(40, 56, 189, 248)),
            Visibility = Visibility.Collapsed
        };

        var canvas = new Canvas();
        canvas.Children.Add(_selBox);
        var grid = new Grid();
        grid.Children.Add(img);
        grid.Children.Add(dim);
        grid.Children.Add(canvas);
        Content = grid;

        MouseLeftButtonDown += (_, e) => { _dragging = true; _start = e.GetPosition(this); _selBox.Visibility = Visibility.Visible; };
        MouseMove += (_, e) =>
        {
            if (!_dragging) return;
            var cur = e.GetPosition(this);
            Canvas.SetLeft(_selBox, Math.Min(_start.X, cur.X));
            Canvas.SetTop(_selBox, Math.Min(_start.Y, cur.Y));
            _selBox.Width = Math.Abs(cur.X - _start.X);
            _selBox.Height = Math.Abs(cur.Y - _start.Y);
        };
        MouseLeftButtonUp += async (_, e) =>
        {
            _dragging = false;
            var end = e.GetPosition(this);
            int rx = Math.Max(0, (int)Math.Min(_start.X, end.X));
            int ry = Math.Max(0, (int)Math.Min(_start.Y, end.Y));
            int rw = Math.Min(_snapshot.PixelWidth - rx, (int)Math.Abs(end.X - _start.X));
            int rh = Math.Min(_snapshot.PixelHeight - ry, (int)Math.Abs(end.Y - _start.Y));
            Hide();
            if (rw > 12 && rh > 12)
            {
                string text = await RunOcrAsync(new CroppedBitmap(_snapshot, new Int32Rect(rx, ry, rw, rh)));
                if (!string.IsNullOrWhiteSpace(text))
                {
                    Clipboard.SetText(text);
                    _onExtracted(text);
                }
            }
            Close();
        };
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
    }

    private static BitmapSource CapturePrimaryScreen(int w, int h)
    {
        IntPtr srcDc = GetDC(IntPtr.Zero);
        IntPtr memDc = CreateCompatibleDC(srcDc);
        IntPtr hBmp = CreateCompatibleBitmap(srcDc, w, h);
        IntPtr old = SelectObject(memDc, hBmp);
        BitBlt(memDc, 0, 0, w, h, srcDc, 0, 0, 0x00CC0020);
        SelectObject(memDc, old);
        var bs = Imaging.CreateBitmapSourceFromHBitmap(hBmp, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
        bs.Freeze();
        DeleteObject(hBmp);
        DeleteDC(memDc);
        ReleaseDC(IntPtr.Zero, srcDc);
        return bs;
    }

    private static async Task<string> RunOcrAsync(BitmapSource cropped)
    {
        try
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(cropped));
            using var ms = new MemoryStream();
            encoder.Save(ms);
            ms.Position = 0;

            var decoder = await Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(ms.AsRandomAccessStream());
            using var softwareBitmap = await decoder.GetSoftwareBitmapAsync();
            var engine = OcrEngine.TryCreateFromUserProfileLanguages();
            if (engine == null) return "";
            var result = await engine.RecognizeAsync(softwareBitmap);
            return result.Text?.Trim() ?? "";
        }
        catch { return ""; }
    }
}

// ---------------- 4. Voice Memo Recorder (Native winmm WAV) ----------------

public sealed class VoiceMemoService
{
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    private static extern int mciSendString(string command, System.Text.StringBuilder? buffer, int bufferSize, IntPtr hwndCallback);

    public bool IsRecording { get; private set; }
    public string? LastSavedFile { get; private set; }

    public string ToggleRecording()
    {
        if (!IsRecording)
        {
            mciSendString("open new Type waveaudio Alias aethermemo", null, 0, IntPtr.Zero);
            mciSendString("record aethermemo", null, 0, IntPtr.Zero);
            IsRecording = true;
            return "Recording voice memo...";
        }
        return StopIfRecording() ?? "Saved";
    }

    public string? StopIfRecording()
    {
        if (!IsRecording) return null;
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "AetherNotch");
        Directory.CreateDirectory(dir);
        string file = Path.Combine(dir, $"Memo_{DateTime.Now:yyyyMMdd_HHmmss}.wav");
        mciSendString($"save aethermemo \"{file}\"", null, 0, IntPtr.Zero);
        mciSendString("close aethermemo", null, 0, IntPtr.Zero);
        IsRecording = false;
        LastSavedFile = file;
        return Path.GetFileName(file);
    }
}
