using System.Numerics;
using NAudio.Wave;

namespace AetherNotch.App.Core;

/// <summary>
/// Real-time 32-band desktop audio spectrum via WASAPI Loopback (zero microphone access).
/// </summary>
public sealed class WasapiLoopbackService : IDisposable
{
    private const int FftSize = 512;
    private const int BandCount = 32;

    private WasapiLoopbackCapture? _capture;
    private readonly float[] _ring = new float[FftSize];
    private int _ringPos;
    private readonly float[] _bands = new float[BandCount];
    private readonly object _lock = new();
    private bool _running;

    public bool HasActiveAudio { get; private set; }

    public void Start()
    {
        if (_running) return;
        try
        {
            _capture = new WasapiLoopbackCapture();
            _capture.DataAvailable += OnDataAvailable;
            _capture.StartRecording();
            _running = true;
        }
        catch { }
    }

    public float[] GetBandsCopy()
    {
        lock (_lock)
        {
            var copy = new float[BandCount];
            Array.Copy(_bands, copy, BandCount);
            return copy;
        }
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        if (e.BytesRecorded <= 0 || _capture == null) return;
        int channels = Math.Max(1, _capture.WaveFormat.Channels);
        int bytesPerFrame = 4 * channels; // 32-bit IEEE float
        int frames = e.BytesRecorded / bytesPerFrame;

        float peak = 0f;
        for (int i = 0; i < frames; i++)
        {
            float sum = 0f;
            int offset = i * bytesPerFrame;
            for (int ch = 0; ch < channels; ch++)
                sum += BitConverter.ToSingle(e.Buffer, offset + ch * 4);
            float mono = sum / channels;
            peak = Math.Max(peak, Math.Abs(mono));
            _ring[_ringPos] = mono;
            _ringPos = (_ringPos + 1) % FftSize;
        }

        HasActiveAudio = peak > 0.0015f;
        if (!HasActiveAudio)
        {
            lock (_lock)
            {
                for (int i = 0; i < BandCount; i++) _bands[i] *= 0.78f;
            }
            return;
        }

        var complex = new Complex[FftSize];
        for (int i = 0; i < FftSize; i++)
        {
            int idx = (_ringPos + i) % FftSize;
            double hann = 0.5 * (1.0 - Math.Cos(2.0 * Math.PI * i / (FftSize - 1)));
            complex[i] = new Complex(_ring[idx] * hann, 0.0);
        }

        FftInPlace(complex);

        int half = FftSize / 2;
        lock (_lock)
        {
            for (int b = 0; b < BandCount; b++)
            {
                int start = (int)Math.Pow(half, (double)b / BandCount);
                int end = Math.Max(start + 1, (int)Math.Pow(half, (double)(b + 1) / BandCount));
                end = Math.Min(end, half);

                double magSum = 0;
                for (int k = start; k < end; k++) magSum += complex[k].Magnitude;
                float val = (float)Math.Clamp((magSum / Math.Max(1, end - start)) * 3.8, 0.0, 1.0);
                _bands[b] = _bands[b] * 0.55f + val * 0.45f;
            }
        }
    }

    private static void FftInPlace(Complex[] buffer)
    {
        int n = buffer.Length;
        int bits = (int)Math.Log2(n);
        for (int j = 1, i = 0; j < n; j++)
        {
            int bit = n >> 1;
            for (; (i & bit) != 0; bit >>= 1) i ^= bit;
            i ^= bit;
            if (j < i) (buffer[j], buffer[i]) = (buffer[i], buffer[j]);
        }
        for (int len = 2; len <= n; len <<= 1)
        {
            double ang = -2.0 * Math.PI / len;
            var wlen = new Complex(Math.Cos(ang), Math.Sin(ang));
            for (int i = 0; i < n; i += len)
            {
                Complex w = Complex.One;
                for (int j = 0; j < len / 2; j++)
                {
                    Complex u = buffer[i + j];
                    Complex v = buffer[i + j + len / 2] * w;
                    buffer[i + j] = u + v;
                    buffer[i + j + len / 2] = u - v;
                    w *= wlen;
                }
            }
        }
    }

    public void Dispose()
    {
        _running = false;
        if (_capture != null)
        {
            try { _capture.StopRecording(); _capture.Dispose(); } catch { }
            _capture = null;
        }
    }
}
