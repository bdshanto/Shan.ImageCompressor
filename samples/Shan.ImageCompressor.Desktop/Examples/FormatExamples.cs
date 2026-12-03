using System.Diagnostics;
using System.Windows;
using Microsoft.Win32;
using Shan.ImageCompressor.Desktop.Infrastructure;

namespace Shan.ImageCompressor.Desktop.Examples;

public sealed class AnimatedGifExample : SingleCompressionExample
{
    private Field<double> _target = null!, _minWidth = null!, _minQuality = null!;
    private Field<OutputFormat> _output = null!;

    public override string Category => "Formats";
    public override string Title => "Animated GIF";
    public override string Description =>
        "An animated GIF stays animated: every frame is composed as a viewer shows it, re-encoded with one shared palette, and each " +
        "frame stores only the rectangle that changed. Delays and loop count are kept. The palette plays the part of JPEG quality " +
        "(256, 192, 128, 96, 64, 48 … colours) before pixels are dropped. Output = Jpeg or Png gives the first frame as a still.";
    public override InputImage PreferredSample => SampleImages.AnimatedGif;

    protected override void BuildOptions(OptionsForm f)
    {
        _target = f.Slider("Target size (KB)", 10, 1000, 150, 5);
        _minWidth = f.Slider("MinWidth", 1, 1000, 160, 10, hint: "The sample is 320 px wide; the default 400 would stop it shrinking at all.");
        _minQuality = f.Slider("MinQuality", 1, 100, 40, hint: "Set equal to InitialQuality (90) to keep all 256 colours and resize instead.");
        _output = f.Choice("Output", OutputFormat.Auto);
    }

    protected override ImageCompressionOptions BuildOptions() => new()
    {
        TargetSizeKilobytes = _target.Value, MinWidth = (int)_minWidth.Value, MinQuality = (int)_minQuality.Value, Output = _output.Value,
    };
}

public sealed class WebPExample : SingleCompressionExample
{
    private Field<double> _target = null!;
    private Field<OutputFormat> _output = null!;

    public override string Category => "Formats";
    public override string Title => "WebP input";
    public override string Description =>
        "Lossy (VP8) and lossless (VP8L) WebP stills are read, including alpha, ICC and EXIF, decoded bit-for-bit like libwebp. A WebP " +
        "is compressed to JPEG, or to PNG when it has real transparency. Writing WebP is not supported, and an animated WebP is " +
        "rejected with UnsupportedImageException. Try both WebP samples in the input list.";
    public override InputImage PreferredSample => SampleImages.WebPLossless;

    protected override void BuildOptions(OptionsForm f)
    {
        _target = f.Slider("Target size (KB)", 2, 500, 100, 1, hint: "The lossless photo is 424 KB; the alpha badge only 19 KB, so go under that to see it become PNG.");
        _output = f.Choice("Output", OutputFormat.Auto);
    }

    protected override ImageCompressionOptions BuildOptions() => new() { TargetSizeKilobytes = _target.Value, Output = _output.Value };
}

/// <summary>The same picture in every format the library reads, each detected and compressed.</summary>
public sealed class EveryFormatExample : Example
{
    private Field<double> _target = null!;

    public override string Category => "Formats";
    public override string Title => "Every input format";
    public override string Description =>
        "JPEG, PNG, GIF, BMP, TIFF, TGA, PNM, QOI and WebP: the same 1200×800 landscape saved in each (WebP is its own sample), " +
        "detected from the bytes and compressed with the same options. TGA, PNM and QOI are written by this app, since Windows has " +
        "no encoder for them.";
    public override bool UsesInput => false;

    protected override void BuildOptions(OptionsForm f) => _target = f.Slider("Target size (KB)", 10, 2000, 150, 10);

    private ImageCompressionOptions Options() => new() { TargetSizeKilobytes = _target.Value };

    public override string Code(string inputName) =>
        "using Shan.ImageCompressor;\n\n" +
        "string[] files = [\"landscape.jpg\", \"landscape.png\", \"landscape.gif\", \"landscape.bmp\", \"landscape.tif\",\n" +
        "                  \"landscape.tga\", \"landscape.ppm\", \"landscape.qoi\", \"photo-lossless.webp\"];\n" +
        $"var options = {CodeGen.Options(Options())};\n\n" +
        "foreach (var file in files)\n{\n" +
        "    byte[] bytes = File.ReadAllBytes(file);\n" +
        "    ImageFormat format = ImageCompressor.DetectFormat(bytes);   // from the bytes, not the extension\n" +
        "    var result = ImageCompressor.Compress(bytes, options);\n" +
        "    using Stream content = result.Content;\n" +
        "    Console.WriteLine($\"{file}: {format}, {bytes.Length:N0} -> {content.Length:N0} bytes ({result.ContentType})\");\n}\n";

    public override async Task<FrameworkElement> RunAsync(ExampleContext ctx)
    {
        var rows = new List<FormatRow>();
        var options = Options();
        var all = SampleImages.EveryFormat;
        for (int i = 0; i < all.Count; i++)
        {
            ctx.Token.ThrowIfCancellationRequested();
            ctx.Status.Report($"Building and compressing {all[i].FileName}…");
            ctx.Progress.Report((double)i / all.Count);
            var bytes = await all[i].GetBytesAsync();
            var run = await Compression.RunAsync(bytes, all[i].FileName, options, ctx.Token);
            rows.Add(new FormatRow(all[i].FileName, ImageCompressor.DetectFormat(bytes).ToString(), Fmt.Size(bytes.Length),
                Fmt.Size(run.Output.Length), Fmt.Saved(bytes.Length, run.Output.Length), run.ContentType,
                Fmt.Dimensions(ImagePreview.TryGetSize(run.Output)), Fmt.Time(run.Elapsed)));
        }
        return ResultViews.Table(rows, $"Target {Fmt.Size(options.TargetSizeBytes)}");
    }

    private sealed record FormatRow(string File, string Detected, string Before, string After, string Saved, string Output, string Pixels, string Time);
}

/// <summary>DetectFormat / DetectFormatAsync on samples, a mislabelled file and any files the user picks.</summary>
public sealed class DetectionExample : Example
{
    private readonly List<string> _picked = [];

    public override string Category => "Formats";
    public override string Title => "Detect the real format";
    public override string Description =>
        "DetectFormat reads the format from the bytes, not from the file name or a client-claimed content type — so a PNG renamed " +
        "to .jpg is still a PNG, and a text file is Unknown. DetectFormatAsync does the same on a seekable stream and rewinds it. " +
        "The table covers the current input, every built-in sample, two mislabelled files, and any files you add.";

    protected override void BuildOptions(OptionsForm f)
    {
        var label = new System.Windows.Controls.TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
        f.Button("Add files…", () =>
        {
            var dialog = new OpenFileDialog { Multiselect = true, Title = "Files to detect (any kind)" };
            if (dialog.ShowDialog() != true) return;
            _picked.AddRange(dialog.FileNames);
            label.Text = $"{_picked.Count} file(s) added.";
            f.RaiseChanged();
        });
        f.Add(label);
    }

    public override string Code(string inputName) =>
        "using Shan.ImageCompressor;\n\n" +
        "// From a byte[] (or any ReadOnlySpan<byte>)\n" +
        $"ImageFormat format = ImageCompressor.DetectFormat(File.ReadAllBytes(\"{inputName}\"));\n\n" +
        "// From a seekable stream; its position is reset to 0 afterwards\n" +
        $"await using var stream = File.OpenRead(\"{inputName}\");\n" +
        "ImageFormat fromStream = await ImageCompressor.DetectFormatAsync(stream, cancellationToken);\n\n" +
        "if (format == ImageFormat.Unknown)\n    Console.WriteLine(\"Not an image this library recognises\");\n";

    public override async Task<FrameworkElement> RunAsync(ExampleContext ctx)
    {
        var items = new List<(string Name, byte[] Bytes)> { (ctx.InputName + "  (current input)", ctx.Input) };
        foreach (var s in SampleImages.All) items.Add((s.FileName, await s.GetBytesAsync()));
        items.Add(("logo-renamed.jpg  (really a PNG)", await SampleImages.TransparentPng.GetBytesAsync()));
        items.Add(("notes.png  (really text)", "Not an image at all, just text with a .png name."u8.ToArray()));
        foreach (var path in _picked)
            if (File.Exists(path)) items.Add((path, await File.ReadAllBytesAsync(path, ctx.Token)));

        var rows = new List<DetectRow>();
        foreach (var (name, bytes) in items)
        {
            var sw = Stopwatch.StartNew();
            var fromBytes = ImageCompressor.DetectFormat(bytes);
            var micro = sw.Elapsed.TotalMicroseconds;
            using var stream = new MemoryStream(bytes);
            var fromStream = await ImageCompressor.DetectFormatAsync(stream, ctx.Token);
            string ext = Path.GetExtension(name.Split("  ")[0]).TrimStart('.').ToLowerInvariant();
            rows.Add(new DetectRow(name, ext, fromBytes.ToString(), fromStream.ToString(), stream.Position == 0 ? "yes" : "no",
                ExtensionMatches(ext, fromBytes) ? "✓" : "✗ mismatch", $"{micro:0} µs"));
        }
        return ResultViews.Table(rows);
    }

    private static bool ExtensionMatches(string ext, ImageFormat f) => f switch
    {
        ImageFormat.Jpeg => ext is "jpg" or "jpeg" or "jfif",
        ImageFormat.Tiff => ext is "tif" or "tiff",
        ImageFormat.Pnm => ext is "pnm" or "pbm" or "pgm" or "ppm",
        _ => ext == f.ToString().ToLowerInvariant(),
    };

    private sealed record DetectRow(string File, string Extension, string DetectFormat, string DetectFormatAsync, string StreamRewound, string ExtensionMatches, string Time);
}
