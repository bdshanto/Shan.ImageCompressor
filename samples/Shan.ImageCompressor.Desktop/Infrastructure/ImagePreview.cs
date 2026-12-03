using System.Buffers.Binary;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Shan.ImageCompressor.Desktop.Infrastructure;

/// <summary>
/// Shows image bytes on screen. WPF decodes JPEG, PNG, GIF, BMP and TIFF (and WebP when the Windows codec is installed);
/// for TGA, PNM and QOI there is no preview, but the size is still read from the header.
/// Previews show the stored pixels: WPF does not apply EXIF orientation.
/// </summary>
public static class ImagePreview
{
    public static BitmapSource? TryDecode(byte[] bytes, int maxWidth = 1800)
    {
        try
        {
            var size = TryGetSize(bytes);
            var bi = new BitmapImage();
            bi.BeginInit();
            bi.CacheOption = BitmapCacheOption.OnLoad;
            bi.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            if (size is { Width: var w } && w > maxWidth) bi.DecodePixelWidth = maxWidth;
            bi.StreamSource = new MemoryStream(bytes);
            bi.EndInit();
            bi.Freeze();
            return bi;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Pixel size from WPF, or from the header for the formats WPF cannot read.</summary>
    public static (int Width, int Height)? TryGetSize(byte[] bytes)
    {
        try
        {
            var decoder = BitmapDecoder.Create(new MemoryStream(bytes), BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            var f = decoder.Frames[0];
            return (f.PixelWidth, f.PixelHeight);
        }
        catch
        {
            return HeaderSize(bytes);
        }
    }

    private static (int, int)? HeaderSize(byte[] b)
    {
        try
        {
            switch (ImageCompressor.DetectFormat(b))
            {
                case ImageFormat.Qoi:
                    return (BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(4)), BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(8)));
                case ImageFormat.Tga:
                    return (BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(12)), BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(14)));
                case ImageFormat.Pnm:
                {
                    // "P6 <whitespace/comments> width height ..."
                    var text = Encoding.ASCII.GetString(b, 0, Math.Min(b.Length, 512));
                    var tokens = string.Join(' ', text.Split('\n').Select(l => l.Split('#')[0]))
                        .Split((char[])[' ', '\t', '\r'], StringSplitOptions.RemoveEmptyEntries);
                    return (int.Parse(tokens[1]), int.Parse(tokens[2]));
                }
                case ImageFormat.WebP:
                {
                    var chunk = Encoding.ASCII.GetString(b, 12, 4);
                    if (chunk == "VP8X") return (1 + (b[24] | b[25] << 8 | b[26] << 16), 1 + (b[27] | b[28] << 8 | b[29] << 16));
                    if (chunk == "VP8L")
                    {
                        uint bits = BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(21));
                        return ((int)(bits & 0x3FFF) + 1, (int)((bits >> 14) & 0x3FFF) + 1);
                    }
                    if (chunk == "VP8 ")
                        return (BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(26)) & 0x3FFF, BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(28)) & 0x3FFF);
                    return null;
                }
                default:
                    return null;
            }
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Puts the bytes in an Image: an animated GIF plays, anything else shows its first frame.</summary>
    public static bool Show(Image target, byte[] bytes)
    {
        GifPlayer.Stop(target);
        if (ImageCompressor.DetectFormat(bytes) == ImageFormat.Gif && GifPlayer.TryPlay(target, bytes)) return true;
        target.Source = TryDecode(bytes);
        return target.Source != null;
    }
}

/// <summary>Plays an animated GIF in a WPF Image: composes each frame onto the canvas (offsets, disposal) and steps on a timer.</summary>
public static class GifPlayer
{
    private static readonly DependencyProperty TimerProperty =
        DependencyProperty.RegisterAttached("GifTimer", typeof(DispatcherTimer), typeof(GifPlayer));

    public static void Stop(Image image)
    {
        if (image.GetValue(TimerProperty) is DispatcherTimer t) t.Stop();
        image.ClearValue(TimerProperty);
    }

    public static bool TryPlay(Image image, byte[] gif)
    {
        List<(BitmapSource Frame, TimeSpan Delay)> frames;
        try { frames = Compose(gif); }
        catch { return false; }
        if (frames.Count == 0) return false;

        image.Source = frames[0].Frame;
        if (frames.Count == 1) return true;

        int index = 0;
        var timer = new DispatcherTimer { Interval = frames[0].Delay };
        timer.Tick += (_, _) =>
        {
            index = (index + 1) % frames.Count;
            image.Source = frames[index].Frame;
            timer.Interval = frames[index].Delay;
        };
        image.SetValue(TimerProperty, timer);
        image.Unloaded += (_, _) => timer.Stop();
        timer.Start();
        return true;
    }

    private static List<(BitmapSource, TimeSpan)> Compose(byte[] gif)
    {
        var decoder = new GifBitmapDecoder(new MemoryStream(gif), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        int w = Query(decoder.Metadata, "/logscrdesc/Width") ?? decoder.Frames[0].PixelWidth;
        int h = Query(decoder.Metadata, "/logscrdesc/Height") ?? decoder.Frames[0].PixelHeight;

        var result = new List<(BitmapSource, TimeSpan)>();
        BitmapSource? previous = null;
        foreach (var frame in decoder.Frames.Take(500))
        {
            var md = frame.Metadata as BitmapMetadata;
            int left = Query(md, "/imgdesc/Left") ?? 0, top = Query(md, "/imgdesc/Top") ?? 0;
            int delay = Query(md, "/grctlext/Delay") ?? 10;
            int disposal = Query(md, "/grctlext/Disposal") ?? 0;
            var area = new Rect(left, top, frame.PixelWidth, frame.PixelHeight);

            var composed = Render(w, h, dc =>
            {
                if (previous != null) dc.DrawImage(previous, new Rect(0, 0, w, h));
                dc.DrawImage(frame, area);
            });
            result.Add((composed, TimeSpan.FromMilliseconds(Math.Max(20, (delay < 2 ? 10 : delay) * 10))));

            previous = disposal switch
            {
                2 => Render(w, h, dc =>          // restore to background: clear this frame's rectangle
                {
                    dc.PushClip(new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(0, 0, w, h)), new RectangleGeometry(area)));
                    dc.DrawImage(composed, new Rect(0, 0, w, h));
                    dc.Pop();
                }),
                3 => previous,                    // restore to previous
                _ => composed,
            };
        }
        return result;
    }

    private static BitmapSource Render(int w, int h, Action<DrawingContext> draw)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen()) draw(dc);
        var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(visual);
        rtb.Freeze();
        return rtb;
    }

    private static int? Query(BitmapMetadata? md, string query)
    {
        try { return md?.GetQuery(query) is { } v ? Convert.ToInt32(v) : null; }
        catch { return null; }
    }
}
