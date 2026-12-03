using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Shan.ImageCompressor.Desktop.Infrastructure;

// The library has a Shan.ImageCompressor.Color namespace, which would hide WPF's Color in here.
using Color = System.Windows.Media.Color;

/// <summary>Draws the built-in test pictures, so the app needs no image files on disk.</summary>
public static class PixelScene
{
    /// <summary>A photo-like landscape (sky, sun, hills) as BGRA pixels. Noise makes it compress like a real photo.</summary>
    public static byte[] Landscape(int w, int h, int seed, double noise = 10)
    {
        var px = new byte[w * h * 4];
        double sunX = w * 0.72, sunY = h * 0.28, sunR = Math.Min(w, h) * 0.09;
        Parallel.For(0, h, y =>
        {
            uint state = (uint)(seed * 7919 + y * 104729) | 1u;
            double fy = (double)y / h;
            int i = y * w * 4;
            for (int x = 0; x < w; x++, i += 4)
            {
                double fx = (double)x / w;
                double r = 90 + 120 * fy, g = 150 + 70 * fy, b = 245 - 30 * fy;

                double dx = x - sunX, dy = y - sunY, d = Math.Sqrt(dx * dx + dy * dy);
                if (d < sunR) { r = 255; g = 220; b = 120; }
                else
                {
                    double glow = Math.Exp(-(d - sunR) / (h * 0.12));
                    r += (255 - r) * glow * 0.6; g += (230 - g) * glow * 0.5; b += (150 - b) * glow * 0.3;
                }

                double far = h * (0.55 + 0.06 * Math.Sin(fx * 7.1 + seed) + 0.03 * Math.Sin(fx * 23.0));
                if (y > far) { r = 70 + 30 * Math.Sin(fx * 40); g = 110 + 20 * fy; b = 120; }

                double near = h * (0.70 + 0.07 * Math.Sin(fx * 4.3 + 1.7 + seed) + 0.02 * Math.Sin(fx * 31));
                if (y > near)
                {
                    double t = Math.Sin(x * 0.09) * Math.Sin(y * 0.07);
                    r = 50 + 25 * t; g = 120 + 40 * fy + 30 * t; b = 40 + 15 * t;
                }

                state ^= state << 13; state ^= state >> 17; state ^= state << 5;
                double n = ((state & 0xFF) / 255.0 - 0.5) * 2 * noise;
                px[i] = Clamp(b + n); px[i + 1] = Clamp(g + n); px[i + 2] = Clamp(r + n); px[i + 3] = 255;
            }
        });
        return px;
    }

    /// <summary>A round badge on a fully transparent background (BGRA, straight alpha).</summary>
    public static byte[] Badge(int size, double noise = 6)
    {
        var px = new byte[size * size * 4];
        double c = size / 2.0, radius = size * 0.46;
        Parallel.For(0, size, y =>
        {
            uint state = (uint)(y * 2654435761u) | 1u;
            int i = y * size * 4;
            for (int x = 0; x < size; x++, i += 4)
            {
                double dx = x - c, dy = y - c, d = Math.Sqrt(dx * dx + dy * dy);
                double alpha = Math.Clamp(radius - d, 0, 1);           // soft 1px edge
                if (alpha <= 0) continue;                               // stays transparent
                double t = d / radius;
                double r = 80 + 140 * (1 - t), g = 90 + 40 * Math.Sin(t * 9), b = 230 - 90 * t;
                if (t > 0.82 && t < 0.9) { r = g = b = 250; }           // white ring
                state ^= state << 13; state ^= state >> 17; state ^= state << 5;
                double n = ((state & 0xFF) / 255.0 - 0.5) * 2 * noise;
                px[i] = Clamp(b + n); px[i + 1] = Clamp(g + n); px[i + 2] = Clamp(r + n);
                px[i + 3] = (byte)(alpha * 255);
            }
        });
        return px;
    }

    public static BitmapSource ToBitmap(byte[] bgra, int w, int h)
    {
        var bmp = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, bgra, w * 4);
        bmp.Freeze();
        return bmp;
    }

    /// <summary>Draws a caption onto a picture. Must run on an STA thread (see <see cref="Sta"/>).</summary>
    public static BitmapSource WithCaption(BitmapSource source, string caption, bool arrowUp = false)
    {
        int w = source.PixelWidth, h = source.PixelHeight;
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawImage(source, new Rect(0, 0, w, h));
            double em = Math.Max(14, h / 22.0);
            var text = new FormattedText(caption, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface("Segoe UI Semibold"), em, Brushes.White, 1.0);
            dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)), null,
                new Rect(em * 0.6, em * 0.6, text.Width + em, text.Height + em * 0.5), em / 3, em / 3);
            dc.DrawText(text, new Point(em * 1.1, em * 0.85));
            if (arrowUp)
            {
                double ax = w / 2.0, ay = h * 0.12, s = h * 0.12;
                var arrow = new StreamGeometry();
                using (var g = arrow.Open())
                {
                    g.BeginFigure(new Point(ax, ay), true, true);
                    g.LineTo(new Point(ax + s * 0.6, ay + s), true, false);
                    g.LineTo(new Point(ax - s * 0.6, ay + s), true, false);
                }
                dc.DrawGeometry(Brushes.OrangeRed, new Pen(Brushes.White, 4), arrow);
                var up = new FormattedText("UP", CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    new Typeface("Segoe UI Black"), s * 0.45, Brushes.White, 1.0);
                dc.DrawText(up, new Point(ax - up.Width / 2, ay + s * 1.05));
            }
        }
        var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(visual);
        rtb.Freeze();
        return rtb;
    }

    private static byte Clamp(double v) => (byte)Math.Clamp((int)v, 0, 255);
}
