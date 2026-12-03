using System.Reflection;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Shan.ImageCompressor.Desktop.Infrastructure;

/// <summary>An input image: a built-in sample (made on first use) or a file the user opened.</summary>
public sealed class InputImage
{
    private readonly Func<byte[]> _factory;
    private Task<byte[]>? _bytes;

    public InputImage(string name, string fileName, string description, Func<byte[]> factory, bool isBuiltIn = true)
    {
        Name = name; FileName = fileName; Description = description; _factory = factory; IsBuiltIn = isBuiltIn;
    }

    public string Name { get; }
    public string FileName { get; }
    public string Description { get; }
    public bool IsBuiltIn { get; }

    /// <summary>The bytes, built once on a background STA thread (WPF encoders need STA).</summary>
    public Task<byte[]> GetBytesAsync() => _bytes ??= Sta.Run(_factory);

    public static InputImage FromFile(string path)
    {
        var bytes = File.ReadAllBytes(path);
        return new InputImage(Path.GetFileName(path), Path.GetFileName(path), path, () => bytes, isBuiltIn: false);
    }

    public override string ToString() => Name;
}

/// <summary>The built-in test pictures. Every format the library reads is covered, so nothing needs to be on disk.</summary>
public static class SampleImages
{
    public static readonly InputImage Photo = new(
        "Photo — JPEG 3200×2000 with EXIF", "photo.jpg",
        "A noisy landscape saved as a high-quality JPEG, with camera make/model, date and GPS in EXIF.",
        () => Jpeg(Captioned(PixelScene.Landscape(3200, 2000, 1, 12), 3200, 2000, "Shan.ImageCompressor sample photo"), 96, withExif: true, orientation: null));

    public static readonly InputImage PhonePhoto = new(
        "Phone photo — EXIF orientation 6", "phone-portrait.jpg",
        "Pixels stored sideways with EXIF orientation 6, like a phone held upright. The library rotates it upright.",
        () => PhonePortrait());

    public static readonly InputImage TransparentPng = new(
        "Logo with transparency — PNG 1400×1400", "logo.png",
        "A badge on a fully transparent background. With Output = Auto it stays PNG.",
        () => Encode(new PngBitmapEncoder(), PixelScene.ToBitmap(PixelScene.Badge(1400), 1400, 1400)));

    public static readonly InputImage AnimatedGif = new(
        "Animated GIF — 30 frames 320×240", "animated.gif",
        "30 frames, 80 ms each, looping forever.", () => Resource("animated.gif"));

    public static readonly InputImage WebPLossless = new(
        "WebP lossless — 1000×625", "photo-lossless.webp",
        "A lossless (VP8L) WebP photo.", () => Resource("photo-lossless.webp"));

    public static readonly InputImage WebPAlpha = new(
        "WebP lossy with alpha — 800×800", "badge-alpha.webp",
        "A lossy (VP8) WebP with an alpha plane.", () => Resource("badge-alpha.webp"));

    public static readonly InputImage AnimatedWebP = new(
        "Animated WebP — unsupported", "animated.webp",
        "Animated WebP is detected but cannot be compressed: UnsupportedImageException.", () => Resource("animated.webp"));

    private const int FW = 1200, FH = 800;
    private static readonly Lazy<byte[]> FormatPixels = new(() => PixelScene.Landscape(FW, FH, 3, 10));

    public static readonly InputImage Bmp = Format("BMP", "landscape.bmp", () => Encode(new BmpBitmapEncoder(), FormatBitmap()));
    public static readonly InputImage Tiff = Format("TIFF (LZW)", "landscape.tif", () => Encode(new TiffBitmapEncoder { Compression = TiffCompressOption.Lzw }, FormatBitmap()));
    public static readonly InputImage Png = Format("PNG", "landscape.png", () => Encode(new PngBitmapEncoder(), FormatBitmap()));
    public static readonly InputImage JpegSmall = Format("JPEG", "landscape.jpg", () => Jpeg(FormatBitmap(), 95, false, null));
    public static readonly InputImage GifStill = Format("GIF (still)", "landscape.gif", () => Encode(new GifBitmapEncoder(), FormatBitmap()));
    public static readonly InputImage Tga = Format("TGA", "landscape.tga", () => RawEncoders.Tga(FormatPixels.Value, FW, FH));
    public static readonly InputImage Ppm = Format("PNM (PPM)", "landscape.ppm", () => RawEncoders.Ppm(FormatPixels.Value, FW, FH));
    public static readonly InputImage Qoi = Format("QOI", "landscape.qoi", () => RawEncoders.Qoi(FormatPixels.Value, FW, FH));

    public static IReadOnlyList<InputImage> All { get; } =
    [
        Photo, PhonePhoto, TransparentPng, AnimatedGif, WebPLossless, WebPAlpha, AnimatedWebP,
        JpegSmall, Png, GifStill, Bmp, Tiff, Tga, Ppm, Qoi,
    ];

    /// <summary>The same picture in every input format, plus WebP: one row per format the library reads.</summary>
    public static IReadOnlyList<InputImage> EveryFormat { get; } = [JpegSmall, Png, GifStill, Bmp, Tiff, Tga, Ppm, Qoi, WebPLossless];

    private static InputImage Format(string label, string file, Func<byte[]> factory) =>
        new($"{label} — {FW}×{FH}", file, $"The same landscape saved as {label}.", factory);

    private static BitmapSource FormatBitmap() => PixelScene.ToBitmap(FormatPixels.Value, FW, FH);

    private static BitmapSource Captioned(byte[] px, int w, int h, string caption, bool arrow = false) =>
        PixelScene.WithCaption(PixelScene.ToBitmap(px, w, h), caption, arrow);

    private static byte[] PhonePortrait()
    {
        // Upright the picture is portrait 1500×2000. A phone sensor stores it landscape (rotated 90° anticlockwise)
        // and sets EXIF orientation 6 = "rotate 90° clockwise to display".
        var upright = Captioned(PixelScene.Landscape(1500, 2000, 2, 12), 1500, 2000, "Upright", arrow: true);
        var stored = new TransformedBitmap(upright, new RotateTransform(-90));
        stored.Freeze();
        return Jpeg(stored, 95, withExif: true, orientation: 6);
    }

    private static byte[] Jpeg(BitmapSource source, int quality, bool withExif, ushort? orientation)
    {
        BitmapMetadata? md = null;
        if (withExif || orientation != null)
        {
            md = new BitmapMetadata("jpg");
            TrySet(() => md.CameraManufacturer = "Shan Demo Camera Co.");
            TrySet(() => md.CameraModel = "Sample X100");
            TrySet(() => md.ApplicationName = "Shan.ImageCompressor Desktop Samples");
            TrySet(() => md.SetQuery("/app1/ifd/exif/{ushort=36867}", "2026:12:03 10:30:00"));
            // GPS: 23°48'N 90°24'E, so "strip GPS from uploads" has something to strip.
            TrySet(() => md.SetQuery("/app1/ifd/gps/{ushort=1}", "N"));
            TrySet(() => md.SetQuery("/app1/ifd/gps/{ushort=2}", new[] { Rational(23), Rational(48), Rational(0) }));
            TrySet(() => md.SetQuery("/app1/ifd/gps/{ushort=3}", "E"));
            TrySet(() => md.SetQuery("/app1/ifd/gps/{ushort=4}", new[] { Rational(90), Rational(24), Rational(0) }));
            if (orientation is { } o) TrySet(() => md.SetQuery("/app1/ifd/{ushort=274}", o));
        }
        var encoder = new JpegBitmapEncoder { QualityLevel = quality };
        encoder.Frames.Add(BitmapFrame.Create(source, null, md, null));
        using var ms = new MemoryStream();
        encoder.Save(ms);
        return ms.ToArray();
    }

    // WIC stores an EXIF RATIONAL as a 64-bit value: numerator in the low 32 bits, denominator in the high 32.
    private static ulong Rational(uint numerator, uint denominator = 1) => ((ulong)denominator << 32) | numerator;

    private static void TrySet(Action set)
    {
        try { set(); } catch { /* a tag WIC refuses is not worth failing the sample for */ }
    }

    private static byte[] Encode(BitmapEncoder encoder, BitmapSource source)
    {
        encoder.Frames.Add(BitmapFrame.Create(source));
        using var ms = new MemoryStream();
        encoder.Save(ms);
        return ms.ToArray();
    }

    private static byte[] Resource(string name)
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Assets." + name)
            ?? throw new InvalidOperationException($"Embedded sample '{name}' is missing. Run tools/make_samples.py.");
        using var ms = new MemoryStream();
        s.CopyTo(ms);
        return ms.ToArray();
    }
}
