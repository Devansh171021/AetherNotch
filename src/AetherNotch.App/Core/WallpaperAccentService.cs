using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AetherNotch.App.Core;

public static class WallpaperAccentService
{
    private const uint SPI_GETDESKWALLPAPER = 0x0073;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, StringBuilder pvParam, uint fWinIni);

    public static Color SampleDesktopAccent(Color fallback)
    {
        try
        {
            var sb = new StringBuilder(260);
            if (!SystemParametersInfo(SPI_GETDESKWALLPAPER, (uint)sb.Capacity, sb, 0))
                return fallback;

            string path = sb.ToString();
            if (!File.Exists(path)) return fallback;

            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = new Uri(path);
            bmp.DecodePixelWidth = 64;
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();

            int stride = bmp.PixelWidth * 4;
            byte[] pixels = new byte[bmp.PixelHeight * stride];
            bmp.CopyPixels(pixels, stride, 0);

            long rSum = 0, gSum = 0, bSum = 0, weightSum = 0;
            for (int i = 0; i < pixels.Length; i += 4)
            {
                byte b = pixels[i], g = pixels[i + 1], r = pixels[i + 2];
                int max = Math.Max(r, Math.Max(g, b));
                int min = Math.Min(r, Math.Min(g, b));
                int sat = max - min;
                if (sat < 35 || max < 60) continue; // prefer vibrant accents
                int w = sat;
                rSum += r * w; gSum += g * w; bSum += b * w; weightSum += w;
            }

            if (weightSum == 0) return fallback;
            return Color.FromRgb((byte)(rSum / weightSum), (byte)(gSum / weightSum), (byte)(bSum / weightSum));
        }
        catch
        {
            return fallback;
        }
    }
}
