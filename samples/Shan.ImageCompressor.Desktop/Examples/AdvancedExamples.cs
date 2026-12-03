using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Shan.ImageCompressor.Desktop.Infrastructure;

namespace Shan.ImageCompressor.Desktop.Examples;

/// <summary>Compresses a folder (or every built-in sample) with CompressAsync, progress and cancellation.</summary>
public sealed class BatchExample : Example
{
    private static readonly HashSet<string> ImageExtensions =
        [".jpg", ".jpeg", ".jfif", ".png", ".gif", ".bmp", ".tif", ".tiff", ".tga", ".pnm", ".pbm", ".pgm", ".ppm", ".qoi", ".webp"];

    private string? _inputFolder, _outputFolder;
    private Field<double> _target = null!, _files = null!, _cores = null!;
    private TextBlock _folders = null!;

    public override string Category => "Advanced";
    public override string Title => "Batch, async and cancellation";
    public override string Description =>
        "CompressAsync over many files with a CancellationToken: press Cancel (or Esc) while it runs and it stops between passes. " +
        "MaxDegreeOfParallelism bounds the cores one call uses (0 = all, 1 = one core per call, which suits a busy server); the " +
        "output is byte-identical whatever the setting. Without an input folder it runs every built-in sample.";
    public override bool UsesInput => false;

    protected override void BuildOptions(OptionsForm f)
    {
        _target = f.Slider("Target size (KB)", 10, 2000, 200, 10);
        _files = f.Slider("Files at once", 1, Environment.ProcessorCount, Math.Min(4, Environment.ProcessorCount));
        _cores = f.Slider("MaxDegreeOfParallelism", 0, Environment.ProcessorCount, 1, hint: "Per call. 0 = all cores.");
        f.Button("Input folder…", () => { _inputFolder = PickFolder("Folder of images to compress") ?? _inputFolder; ShowFolders(); f.RaiseChanged(); });
        f.Button("Output folder…", () => { _outputFolder = PickFolder("Where to write the results") ?? _outputFolder; ShowFolders(); });
        f.Button("Use built-in samples", () => { _inputFolder = null; ShowFolders(); f.RaiseChanged(); });
        _folders = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
        f.Add(_folders);
        ShowFolders();
    }

    private void ShowFolders() =>
        _folders.Text = $"Input: {_inputFolder ?? "built-in samples"}\nOutput: {_outputFolder ?? "not saved (choose a folder to write files)"}";

    private static string? PickFolder(string title)
    {
        var dialog = new OpenFolderDialog { Title = title };
        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }

    private ImageCompressionOptions Options() => new() { TargetSizeKilobytes = _target.Value, MaxDegreeOfParallelism = (int)_cores.Value };

    public override string Code(string inputName) =>
        "using Shan.ImageCompressor;\n\n" +
        $"var options = {CodeGen.Options(Options())};\n" +
        $"using var cts = new CancellationTokenSource();   // cts.Cancel() from a button stops the batch\n\n" +
        $"var files = Directory.EnumerateFiles(@\"{_inputFolder ?? "C:\\photos"}\");\n" +
        $"var parallel = new ParallelOptions {{ MaxDegreeOfParallelism = {(int)_files.Value}, CancellationToken = cts.Token }};\n\n" +
        "await Parallel.ForEachAsync(files, parallel, async (file, ct) =>\n{\n" +
        "    try\n    {\n" +
        "        await using var input = File.OpenRead(file);\n" +
        "        var result = await ImageCompressor.CompressAsync(input, options, ct);\n" +
        "        await using Stream content = result.Content;\n" +
        $"        await using var output = File.Create(Path.Combine(@\"{_outputFolder ?? "C:\\photos\\small"}\", Path.GetFileNameWithoutExtension(file) + result.Extension));\n" +
        "        await content.CopyToAsync(output, ct);\n" +
        "    }\n" +
        "    catch (ImageCompressionException e)\n    {\n" +
        "        Console.WriteLine($\"{file}: skipped, {e.Message}\");   // not an image, or not supported: keep going\n" +
        "    }\n});\n";

    public override async Task<FrameworkElement> RunAsync(ExampleContext ctx)
    {
        var jobs = new List<(string Name, Func<Task<byte[]>> Load)>();
        if (_inputFolder != null)
        {
            foreach (var path in Directory.EnumerateFiles(_inputFolder).Where(p => ImageExtensions.Contains(Path.GetExtension(p).ToLowerInvariant())))
                jobs.Add((Path.GetFileName(path), () => File.ReadAllBytesAsync(path, ctx.Token)));
        }
        else
        {
            foreach (var s in SampleImages.All) jobs.Add((s.FileName, s.GetBytesAsync));
        }
        if (jobs.Count == 0) return ResultViews.Message("No image files found in the input folder.");
        if (_outputFolder != null) Directory.CreateDirectory(_outputFolder);

        var options = Options();
        var rows = new ConcurrentBag<(int Index, BatchRow Row)>();
        int done = 0;
        string note;
        var started = DateTime.Now;
        try
        {
            var parallel = new ParallelOptions { MaxDegreeOfParallelism = (int)_files.Value, CancellationToken = ctx.Token };
            await Parallel.ForEachAsync(jobs.Select((j, i) => (j, i)), parallel, async (item, ct) =>
            {
                var (job, index) = item;
                var bytes = await job.Load();
                BatchRow row;
                try
                {
                    var run = await Compression.RunAsync(bytes, job.Name, options, ct, ApiStyle.Async);
                    if (_outputFolder != null) await File.WriteAllBytesAsync(Path.Combine(_outputFolder, run.OutputFileName), run.Output, ct);
                    row = new BatchRow(job.Name, Fmt.Size(bytes.Length), Fmt.Size(run.Output.Length), Fmt.Saved(bytes.Length, run.Output.Length),
                        run.ContentType, Fmt.Time(run.Elapsed), run.WasCompressed ? "compressed" : "already small");
                }
                catch (ImageCompressionException e)
                {
                    row = new BatchRow(job.Name, Fmt.Size(bytes.Length), "—", "—", "—", "—", $"{e.GetType().Name}: kept original");
                }
                rows.Add((index, row));
                int n = Interlocked.Increment(ref done);
                ctx.Progress.Report((double)n / jobs.Count);
                ctx.Status.Report($"{n} / {jobs.Count} done");
            });
            note = $"{jobs.Count} file(s) in {Fmt.Time(DateTime.Now - started)}" + (_outputFolder != null ? $", written to {_outputFolder}" : "");
        }
        catch (OperationCanceledException)
        {
            note = $"Cancelled after {done} of {jobs.Count} file(s). The finished ones are below.";
        }

        var panel = new StackPanel();
        panel.Children.Add(ResultViews.Message(note));
        var table = ResultViews.Table(rows.OrderBy(r => r.Index).Select(r => r.Row));
        table.Margin = new Thickness(0, 10, 0, 0);
        panel.Children.Add(table);
        return panel;
    }

    private sealed record BatchRow(string File, string Before, string After, string Saved, string Output, string Time, string Status);
}

/// <summary>Every way a call can fail, caught and reported.</summary>
public sealed class ErrorsExample : Example
{
    public override string Category => "Advanced";
    public override string Title => "Errors and keeping the original";
    public override string Description =>
        "A call returns a result or throws one of two exceptions, both deriving from ImageCompressionException and carrying the " +
        "detected Format: InvalidImageException (corrupt, truncated, not an image, over MaxPixels) and UnsupportedImageException " +
        "(animated WebP, arithmetic-coded JPEG, JPEG-compressed TIFF). Unusable options throw ArgumentOutOfRangeException before " +
        "any work. The common pattern: compress when you can, keep the original bytes when you can't.";
    public override bool UsesInput => false;

    protected override void BuildOptions(OptionsForm f) =>
        f.Note("Runs every scenario below with built-in inputs. Nothing to configure.");

    public override string Code(string inputName) =>
        """
        using Shan.ImageCompressor;

        byte[] upload = File.ReadAllBytes("upload.bin");
        byte[] stored;
        try
        {
            var result = ImageCompressor.Compress(upload, new ImageCompressionOptions { TargetSizeKilobytes = 500 });
            using Stream content = result.Content;
            stored = ((MemoryStream)content).ToArray();
        }
        catch (UnsupportedImageException e)
        {
            stored = upload;                     // a real image we cannot re-encode (e.g. animated WebP): keep it
            Console.WriteLine($"Kept the original {e.Format}");
        }
        catch (InvalidImageException e)
        {
            // corrupt, truncated, not an image, or over MaxPixels: reject the upload
            throw new InvalidOperationException($"Rejected: {e.Message} (looked like {e.Format})", e);
        }
        // ArgumentOutOfRangeException means the options are wrong: a bug to fix, not an input to handle.
        """;

    public override async Task<FrameworkElement> RunAsync(ExampleContext ctx)
    {
        var photo = await SampleImages.JpegSmall.GetBytesAsync();
        var png = await SampleImages.Png.GetBytesAsync();
        var animatedWebP = await SampleImages.AnimatedWebP.GetBytesAsync();
        var text = "This is a text file, not an image."u8.ToArray();
        var corruptPng = (byte[])png.Clone();
        for (int i = png.Length / 2; i < png.Length / 2 + 400; i++) corruptPng[i] ^= 0x5A;

        var scenarios = new (string Name, byte[] Input, ImageCompressionOptions Options, bool PreCancelled)[]
        {
            ("Text bytes, under the target", text, new(), false),
            ("Text bytes, with an edit (MaxWidth = 100)", text, new() { MaxWidth = 100 }, false),
            ("Truncated JPEG (first 40 %)", photo[..(photo.Length * 4 / 10)], new() { TargetSizeKilobytes = 20 }, false),
            ("Corrupted PNG (400 bytes flipped)", corruptPng, new() { TargetSizeKilobytes = 20 }, false),
            ("Over MaxPixels (500,000; image is 960,000)", photo, new() { MaxPixels = 500_000, TargetSizeKilobytes = 20 }, false),
            ("Animated WebP that needs compressing", animatedWebP, new() { TargetSizeBytes = 1 }, false),
            ("Animated WebP → keep the original", animatedWebP, new() { TargetSizeBytes = 1 }, false),
            ("ShrinkFactor = 1", photo, new() { ShrinkFactor = 1 }, false),
            ("MinWidth = 0", photo, new() { MinWidth = 0 }, false),
            ("Pixels and percent together", photo, new() { ResizeWidthPixels = 800, ResizeWidthPercent = 50 }, false),
            ("Crop starting outside the image", photo, new() { Crop = new CropRegion(5000, 5000, 100, 100) }, false),
            ("Token already cancelled", photo, new() { TargetSizeKilobytes = 20 }, true),
        };

        var rows = new List<ErrorRow>();
        foreach (var (name, input, options, preCancelled) in scenarios)
        {
            ctx.Status.Report(name + "…");
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ctx.Token);
            if (preCancelled) cts.Cancel();
            try
            {
                var result = await Task.Run(() => ImageCompressor.CompressAsync(new MemoryStream(input), options, cts.Token));
                var size = Compression.ReadAll(result).Length;
                rows.Add(new ErrorRow(name, "✓ result", "—", $"{result.ContentType}, {Fmt.Size(size)}, WasCompressed = {result.WasCompressed}"));
            }
            catch (UnsupportedImageException e) when (name.Contains("keep the original"))
            {
                rows.Add(new ErrorRow(name, "kept original", e.Format.ToString(), $"Caught UnsupportedImageException; stored the {Fmt.Size(input.Length)} upload as-is."));
            }
            catch (ImageCompressionException e)
            {
                rows.Add(new ErrorRow(name, e.GetType().Name, e.Format.ToString(), e.Message));
            }
            catch (ArgumentOutOfRangeException e)
            {
                rows.Add(new ErrorRow(name, nameof(ArgumentOutOfRangeException), "—", e.Message.Split(['\r', '\n'])[0]));
            }
            catch (OperationCanceledException e) when (!ctx.Token.IsCancellationRequested)
            {
                rows.Add(new ErrorRow(name, e.GetType().Name, "—", e.Message));
            }
        }
        return ResultViews.Table(rows);
    }

    private sealed record ErrorRow(string Scenario, string Outcome, string Format, string Detail);
}

/// <summary>Every option on one page.</summary>
public sealed class PlaygroundExample : SingleCompressionExample
{
    private Field<double> _target = null!, _initial = null!, _minQ = null!, _minW = null!, _shrink = null!, _passes = null!, _maxPixels = null!;
    private Field<double> _rw = null!, _rh = null!, _pw = null!, _ph = null!, _maxW = null!, _maxH = null!, _cores = null!;
    private Field<double> _cx = null!, _cy = null!, _cw = null!, _ch = null!;
    private Field<bool> _ratio = null!, _crop = null!, _flipH = null!, _flipV = null!, _keep = null!, _srgb = null!;
    private Field<OutputFormat> _output = null!;
    private Field<Rotation> _rotate = null!;
    private Field<ResizeFilter> _filter = null!;
    private Field<ApiStyle> _style = null!;

    public override string Category => "Advanced";
    public override string Title => "Playground: every option";
    public override string Description =>
        "Every ImageCompressionOptions property on one page, starting from the defaults. The code panel lists only what you change. " +
        "Invalid combinations (MinQuality above InitialQuality is fine, pixels plus percent is not) are reported as the library throws them.";

    protected override void BuildOptions(OptionsForm f)
    {
        f.Header("Size");
        _target = f.Slider("TargetSizeKilobytes", 1, 8000, 768, 1);
        _initial = f.Slider("InitialQuality", 1, 100, 90);
        _minQ = f.Slider("MinQuality", 1, 100, 40);
        _minW = f.Slider("MinWidth", 1, 4000, 400, 10);
        _shrink = f.Slider("ShrinkFactor", 0.5, 0.99, 0.8, 0.01, "0.00");
        _passes = f.Slider("MaxPasses", 1, 50, 25);
        _maxPixels = f.Slider("MaxPixels (millions)", 1, 200, 50);
        f.Header("Resize");
        _rw = f.Slider("ResizeWidthPixels", 0, 6400, 0, 10);
        _rh = f.Slider("ResizeHeightPixels", 0, 6400, 0, 10);
        _pw = f.Slider("ResizeWidthPercent", 0, 400, 0, 5);
        _ph = f.Slider("ResizeHeightPercent", 0, 400, 0, 5);
        _ratio = f.Check("MaintainAspectRatio", true);
        _maxW = f.Slider("MaxWidth", 0, 6400, 0, 10);
        _maxH = f.Slider("MaxHeight", 0, 6400, 0, 10);
        _filter = f.Choice("Filter", ResizeFilter.Box);
        f.Header("Edit");
        _crop = f.Check("Crop", false);
        _cx = f.Slider("Crop X", 0, 6000, 0, 10);
        _cy = f.Slider("Crop Y", 0, 6000, 0, 10);
        _cw = f.Slider("Crop Width", 1, 6000, 1000, 10);
        _ch = f.Slider("Crop Height", 1, 6000, 1000, 10);
        _rotate = f.Choice("Rotate", Rotation.None);
        _flipH = f.Check("FlipHorizontal", false);
        _flipV = f.Check("FlipVertical", false);
        f.Header("Output");
        _output = f.Choice("Output", OutputFormat.Auto);
        _keep = f.Check("KeepMetadata", false);
        _srgb = f.Check("ConvertToSrgb", true);
        _cores = f.Slider("MaxDegreeOfParallelism", 0, Environment.ProcessorCount, 0);
        _style = f.Choice("API", [("Compress(byte[])", ApiStyle.Bytes), ("Compress(Stream)", ApiStyle.Stream), ("CompressAsync(Stream)", ApiStyle.Async)], ApiStyle.Bytes);
        f.Changed += UpdateEnabled;
        UpdateEnabled();
    }

    private void UpdateEnabled() => _cx.IsEnabled = _cy.IsEnabled = _cw.IsEnabled = _ch.IsEnabled = _crop.Value;

    protected override ApiStyle Style => _style.Value;

    protected override ImageCompressionOptions BuildOptions() => new()
    {
        TargetSizeKilobytes = _target.Value,
        InitialQuality = (int)_initial.Value,
        MinQuality = (int)_minQ.Value,
        MinWidth = (int)_minW.Value,
        ShrinkFactor = Math.Round(_shrink.Value, 2),
        MaxPasses = (int)_passes.Value,
        MaxPixels = (long)_maxPixels.Value * 1_000_000,
        ResizeWidthPixels = (int)_rw.Value,
        ResizeHeightPixels = (int)_rh.Value,
        ResizeWidthPercent = _pw.Value,
        ResizeHeightPercent = _ph.Value,
        MaintainAspectRatio = _ratio.Value,
        MaxWidth = (int)_maxW.Value,
        MaxHeight = (int)_maxH.Value,
        Filter = _filter.Value,
        Crop = _crop.Value ? new CropRegion((int)_cx.Value, (int)_cy.Value, (int)_cw.Value, (int)_ch.Value) : null,
        Rotate = _rotate.Value,
        FlipHorizontal = _flipH.Value,
        FlipVertical = _flipV.Value,
        Output = _output.Value,
        KeepMetadata = _keep.Value,
        ConvertToSrgb = _srgb.Value,
        MaxDegreeOfParallelism = (int)_cores.Value,
    };

    protected override FrameworkElement? Extra(CompressionRun run) => MetadataExample.MetadataTables(run);
}

public static class ExampleCatalog
{
    public static IReadOnlyList<Example> All { get; } =
    [
        new CompressToTargetExample(), new SteerShrinkExample(),
        new PixelResizeExample(), new PercentResizeExample(), new FitBoxExample(), new FilterComparisonExample(),
        new CropRotateFlipExample(), new AutoOrientExample(),
        new OutputFormatExample(), new MetadataExample(),
        new AnimatedGifExample(), new WebPExample(), new EveryFormatExample(), new DetectionExample(),
        new BatchExample(), new ErrorsExample(), new PlaygroundExample(),
    ];
}
