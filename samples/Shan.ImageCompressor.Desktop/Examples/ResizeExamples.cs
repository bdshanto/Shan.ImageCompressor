using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Shan.ImageCompressor.Desktop.Infrastructure;

namespace Shan.ImageCompressor.Desktop.Examples;

public sealed class PixelResizeExample : SingleCompressionExample
{
    private Field<double> _width = null!, _height = null!, _target = null!;
    private Field<bool> _keepRatio = null!;
    private Field<ResizeFilter> _filter = null!;

    public override string Category => "Resizing";
    public override string Title => "Resize by pixels (like Paint)";
    public override string Description =>
        "ResizeWidthPixels / ResizeHeightPixels work like the Resize dialog in Windows Paint. Give one side and the other follows; " +
        "give both to fit inside them; untick MaintainAspectRatio to stretch to exactly that size. Unlike MaxWidth/MaxHeight this " +
        "can enlarge, and the size you ask for is kept: to meet the target only JPEG quality is lowered. 0 = not set.";
    public override InputImage PreferredSample => SampleImages.Photo;

    protected override void BuildOptions(OptionsForm f)
    {
        _width = f.Slider("ResizeWidthPixels", 0, 6400, 800, 10, hint: "0 = not set.");
        _height = f.Slider("ResizeHeightPixels", 0, 6400, 0, 10, hint: "0 = not set.");
        _keepRatio = f.Check("MaintainAspectRatio", true, "Paint's checkbox. Off: stretch to exactly the width and height given.");
        _filter = f.Choice("Filter", ResizeFilter.Box, "Also used when enlarging: Box keeps hard pixel edges, the others smooth.");
        _target = f.Slider("Target size (KB)", 20, 4000, 768, 10);
    }

    protected override ImageCompressionOptions BuildOptions() => new()
    {
        ResizeWidthPixels = (int)_width.Value,
        ResizeHeightPixels = (int)_height.Value,
        MaintainAspectRatio = _keepRatio.Value,
        Filter = _filter.Value,
        TargetSizeKilobytes = _target.Value,
    };
}

public sealed class PercentResizeExample : SingleCompressionExample
{
    private Field<double> _width = null!, _height = null!;
    private Field<bool> _keepRatio = null!;

    public override string Category => "Resizing";
    public override string Title => "Resize by percentage";
    public override string Description =>
        "ResizeWidthPercent / ResizeHeightPercent: 50 = half, 200 = double, 0 = not set. With MaintainAspectRatio the height gets " +
        "the same percentage (with both set, the smaller one wins); without it each side scales on its own. Pixels and percentages " +
        "cannot be combined — the library rejects that with ArgumentOutOfRangeException.";
    public override InputImage PreferredSample => SampleImages.Photo;

    protected override void BuildOptions(OptionsForm f)
    {
        _width = f.Slider("ResizeWidthPercent", 0, 400, 50, 5);
        _height = f.Slider("ResizeHeightPercent", 0, 400, 0, 5);
        _keepRatio = f.Check("MaintainAspectRatio", true);
    }

    protected override ImageCompressionOptions BuildOptions() => new()
    {
        ResizeWidthPercent = _width.Value,
        ResizeHeightPercent = _height.Value,
        MaintainAspectRatio = _keepRatio.Value,
    };
}

public sealed class FitBoxExample : SingleCompressionExample
{
    private Field<double> _maxWidth = null!, _maxHeight = null!;

    public override string Category => "Resizing";
    public override string Title => "Fit inside a box (MaxWidth / MaxHeight)";
    public override string Description =>
        "Fit the image inside a box, keeping its proportions. It never enlarges, and it applies even when the file is already under " +
        "the target; an image that already fits the box is returned untouched. 0 = no limit on that side.";
    public override InputImage PreferredSample => SampleImages.Photo;

    protected override void BuildOptions(OptionsForm f)
    {
        _maxWidth = f.Slider("MaxWidth", 0, 4000, 1200, 10);
        _maxHeight = f.Slider("MaxHeight", 0, 4000, 800, 10);
    }

    protected override ImageCompressionOptions BuildOptions() => new() { MaxWidth = (int)_maxWidth.Value, MaxHeight = (int)_maxHeight.Value };
}

/// <summary>Runs every ResizeFilter on the same input and shows a magnified detail of each.</summary>
public sealed class FilterComparisonExample : Example
{
    private Field<double> _width = null!, _zoom = null!;

    public override string Category => "Resizing";
    public override string Title => "Resize filters compared";
    public override string Description =>
        "Box (default) is exact area averaging: fast, never rings. Triangle is bilinear, CatmullRom bicubic (sharper, faint halo on " +
        "hard edges), Lanczos3 the sharpest and slowest. All weight colour by alpha. Output is forced to PNG and the target set very " +
        "high, so the only difference you see is the filter. The tiles show a magnified detail from the centre.";
    public override InputImage PreferredSample => SampleImages.Photo;

    protected override void BuildOptions(OptionsForm f)
    {
        _width = f.Slider("ResizeWidthPixels", 32, 6400, 480, 16, hint: "Smaller than the input shrinks; larger enlarges.");
        _zoom = f.Slider("Detail zoom", 1, 8, 3);
    }

    private ImageCompressionOptions Options(ResizeFilter filter) => new()
    {
        ResizeWidthPixels = (int)_width.Value, Filter = filter, Output = OutputFormat.Png, TargetSizeKilobytes = 200_000,
    };

    public override string Code(string inputName) =>
        "using Shan.ImageCompressor;\n\n" +
        $"byte[] bytes = File.ReadAllBytes(\"{inputName}\");\n\n" +
        "foreach (var filter in Enum.GetValues<ResizeFilter>())   // Box, Triangle, CatmullRom, Lanczos3\n{\n" +
        "    var result = ImageCompressor.Compress(bytes, new ImageCompressionOptions\n    {\n" +
        $"        ResizeWidthPixels = {(int)_width.Value},\n" +
        "        Filter = filter,\n" +
        "        Output = OutputFormat.Png,          // lossless, so only the filter differs\n" +
        "        TargetSizeKilobytes = 200_000,      // high enough that no size pass runs\n" +
        "    });\n\n" +
        "    using Stream content = result.Content;\n" +
        $"    using var output = File.Create($\"{Path.GetFileNameWithoutExtension(inputName)}-{{filter}}\" + result.Extension);\n" +
        "    content.CopyTo(output);\n}\n";

    public override async Task<FrameworkElement> RunAsync(ExampleContext ctx)
    {
        var tiles = new List<(string, string, byte[])>();
        foreach (var filter in Enum.GetValues<ResizeFilter>())
        {
            ctx.Status.Report($"Resizing with {filter}…");
            var run = await Compression.RunAsync(ctx.Input, ctx.InputName, Options(filter), ctx.Token);
            tiles.Add(($"{filter}", $"{Fmt.Dimensions(ImagePreview.TryGetSize(run.Output))}, {Fmt.Size(run.Output.Length)}, {Fmt.Time(run.Elapsed)}", run.Output));
        }

        var wrap = new WrapPanel();
        int zoom = (int)_zoom.Value;
        foreach (var (caption, detail, bytes) in tiles)
        {
            var panel = new StackPanel { Width = 300 };
            panel.Children.Add(new TextBlock { Text = caption, FontWeight = FontWeights.SemiBold, FontSize = 14 });
            panel.Children.Add(new TextBlock { Text = detail, Foreground = Brushes.DimGray, Margin = new Thickness(0, 0, 0, 6) });
            var detailImage = new Image { Source = Detail(bytes, 300 / zoom), Width = 300, Height = 300, Stretch = Stretch.Fill };
            RenderOptions.SetBitmapScalingMode(detailImage, BitmapScalingMode.NearestNeighbor);
            panel.Children.Add(detailImage);
            var card = ResultViews.Card(panel);
            card.Margin = new Thickness(0, 0, 12, 12);
            wrap.Children.Add(card);
        }
        return wrap;
    }

    /// <summary>A square from the centre of the decoded result.</summary>
    private static BitmapSource? Detail(byte[] bytes, int side)
    {
        var full = ImagePreview.TryDecode(bytes, int.MaxValue);
        if (full == null) return null;
        side = Math.Min(side, Math.Min(full.PixelWidth, full.PixelHeight));
        var crop = new CroppedBitmap(full, new Int32Rect((full.PixelWidth - side) / 2, (full.PixelHeight - side) / 2, side, side));
        crop.Freeze();
        return crop;
    }
}
