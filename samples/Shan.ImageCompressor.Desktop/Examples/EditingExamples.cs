using System.Windows;
using System.Windows.Controls;
using Shan.ImageCompressor.Desktop.Infrastructure;

namespace Shan.ImageCompressor.Desktop.Examples;

public sealed class CropRotateFlipExample : SingleCompressionExample
{
    private Field<bool> _crop = null!, _flipH = null!, _flipV = null!;
    private Field<double> _x = null!, _y = null!, _w = null!, _h = null!;
    private Field<Rotation> _rotate = null!;

    public override string Category => "Editing";
    public override string Title => "Crop, rotate and mirror";
    public override string Description =>
        "Order of events: EXIF orientation, then Crop (on the upright image), then Rotate (clockwise), then FlipHorizontal / " +
        "FlipVertical, then any resize, then the size-driven passes. These edits apply even to a file already under the target. A crop " +
        "that reaches past the edge is clipped; one that starts outside the image throws ArgumentOutOfRangeException.";
    public override InputImage PreferredSample => SampleImages.Photo;

    protected override void BuildOptions(OptionsForm f)
    {
        _crop = f.Check("Crop", true);
        _x = f.Slider("Crop X", 0, 6000, 600, 10);
        _y = f.Slider("Crop Y", 0, 6000, 200, 10);
        _w = f.Slider("Crop Width", 1, 6000, 2000, 10);
        _h = f.Slider("Crop Height", 1, 6000, 1500, 10);
        _rotate = f.Choice("Rotate (clockwise)", Rotation.Rotate90);
        _flipH = f.Check("FlipHorizontal (mirror left-right)", false);
        _flipV = f.Check("FlipVertical (mirror top-bottom)", false);
        f.Changed += () => _x.IsEnabled = _y.IsEnabled = _w.IsEnabled = _h.IsEnabled = _crop.Value;
    }

    protected override ImageCompressionOptions BuildOptions() => new()
    {
        Crop = _crop.Value ? new CropRegion((int)_x.Value, (int)_y.Value, (int)_w.Value, (int)_h.Value) : null,
        Rotate = _rotate.Value,
        FlipHorizontal = _flipH.Value,
        FlipVertical = _flipV.Value,
    };
}

public sealed class AutoOrientExample : SingleCompressionExample
{
    private Field<double> _target = null!;

    public override string Category => "Editing";
    public override string Title => "EXIF auto-orientation";
    public override string Description =>
        "Phones store the sensor's pixels as they come and add an EXIF orientation tag instead of rotating them. The library applies " +
        "that tag before anything else, so the result is upright, and resets it. The preview on the left shows the stored pixels " +
        "as they are (sideways); the arrow in the result points up. An image under the target is returned as-is, tag and all.";
    public override InputImage PreferredSample => SampleImages.PhonePhoto;

    protected override void BuildOptions(OptionsForm f) =>
        _target = f.Slider("Target size (KB)", 20, 2000, 400, 10, hint: "Must be under the input's size, or nothing is decoded.");

    protected override ImageCompressionOptions BuildOptions() => new() { TargetSizeKilobytes = _target.Value };

    protected override FrameworkElement? Extra(CompressionRun run) => MetadataExample.MetadataTables(run);
}

public sealed class MetadataExample : SingleCompressionExample
{
    private Field<bool> _keep = null!, _srgb = null!;
    private Field<double> _target = null!;

    public override string Category => "Output";
    public override string Title => "Metadata and colour profiles";
    public override string Description =>
        "By default every EXIF, GPS, XMP and IPTC block is dropped — what you want for user uploads, since it removes locations. " +
        "KeepMetadata = true carries EXIF (orientation reset) and, when not converted, the ICC profile. ConvertToSrgb (default on) " +
        "converts pixels from an embedded matrix/TRC RGB profile (Adobe RGB, Display P3, …) to sRGB so colours survive losing the " +
        "profile. Open a photo of your own with an ICC profile to see the conversion.";
    public override InputImage PreferredSample => SampleImages.Photo;

    protected override void BuildOptions(OptionsForm f)
    {
        _keep = f.Check("KeepMetadata", false, "Keep EXIF (camera, date, GPS) and the ICC profile when it is not converted.");
        _srgb = f.Check("ConvertToSrgb", true, "Convert from the embedded RGB profile to sRGB, then drop the profile.");
        _target = f.Slider("Target size (KB)", 20, 2000, 400, 10, hint: "Metadata only changes when the image is re-encoded.");
    }

    protected override ImageCompressionOptions BuildOptions() => new()
    {
        KeepMetadata = _keep.Value, ConvertToSrgb = _srgb.Value, TargetSizeKilobytes = _target.Value,
    };

    protected override FrameworkElement? Extra(CompressionRun run) => MetadataTables(run);

    internal static FrameworkElement MetadataTables(CompressionRun run)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        var before = ResultViews.Table(MetadataInspector.Describe(run.Input), "Original metadata");
        var after = ResultViews.Table(MetadataInspector.Describe(run.Output), "Result metadata");
        Grid.SetColumn(after, 2);
        grid.Children.Add(before);
        grid.Children.Add(after);
        return grid;
    }
}

public sealed class OutputFormatExample : SingleCompressionExample
{
    private Field<OutputFormat> _output = null!;
    private Field<double> _target = null!;

    public override string Category => "Output";
    public override string Title => "Choose the output format";
    public override string Description =>
        "Output = Auto writes JPEG, or PNG when the image has real transparency (JPEG would lose it). Force Jpeg to flatten " +
        "transparency onto white, or Png to keep every pixel lossless (then only dimensions can shrink). Output is always baseline " +
        "JPEG (4:2:0 below quality 90, 4:4:4 from 90 up) or 8-bit PNG.";
    public override InputImage PreferredSample => SampleImages.TransparentPng;

    protected override void BuildOptions(OptionsForm f)
    {
        _output = f.Choice("Output", OutputFormat.Auto);
        _target = f.Slider("Target size (KB)", 10, 4000, 200, 10, hint: "The format only changes when the file is re-encoded.");
    }

    protected override ImageCompressionOptions BuildOptions() => new() { Output = _output.Value, TargetSizeKilobytes = _target.Value };
}
