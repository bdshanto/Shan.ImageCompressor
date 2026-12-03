using Shan.ImageCompressor.Desktop.Infrastructure;

namespace Shan.ImageCompressor.Desktop.Examples;

public sealed class CompressToTargetExample : SingleCompressionExample
{
    private Field<double> _target = null!;
    private Field<ApiStyle> _style = null!;

    public override string Category => "Basics";
    public override string Title => "Compress to a target size";
    public override string Description =>
        "The one option most callers need: say how big the file may be and the library finds the JPEG quality and dimensions " +
        "that fit. A file already at or under the target comes back untouched (WasCompressed = false). The same call exists for a " +
        "byte[], a Stream, and asynchronously with a CancellationToken; the output is identical.";
    public override InputImage PreferredSample => SampleImages.Photo;

    protected override void BuildOptions(OptionsForm f)
    {
        _target = f.Slider("Target size (KB)", 20, 2000, 300, 10, hint: "TargetSizeKilobytes. 1 KB = 1024 bytes; default 768.");
        _style = f.Choice("API", [("Compress(byte[], options)", ApiStyle.Bytes), ("Compress(Stream, options)", ApiStyle.Stream),
            ("await CompressAsync(Stream, options, ct)", ApiStyle.Async)], ApiStyle.Bytes);
    }

    protected override ApiStyle Style => _style.Value;

    protected override ImageCompressionOptions BuildOptions() => new() { TargetSizeKilobytes = _target.Value };
}

public sealed class SteerShrinkExample : SingleCompressionExample
{
    private Field<double> _target = null!, _initial = null!, _min = null!, _minWidth = null!, _shrink = null!, _passes = null!;

    public override string Category => "Basics";
    public override string Title => "Steer how it shrinks";
    public override string Description =>
        "Each pass first lowers JPEG quality by 10, from InitialQuality down to MinQuality; only then are both dimensions multiplied " +
        "by ShrinkFactor, never going under MinWidth (the last step lands exactly on it). Set MinQuality = InitialQuality to keep " +
        "quality fixed and resize instead. MaxPasses caps the attempts. Transparent PNG output can only resize.";
    public override InputImage PreferredSample => SampleImages.Photo;

    protected override void BuildOptions(OptionsForm f)
    {
        _target = f.Slider("Target size (KB)", 20, 2000, 150, 10);
        _initial = f.Slider("InitialQuality", 1, 100, 90);
        _min = f.Slider("MinQuality", 1, 100, 75, hint: "Quality stops stepping down here; after that only pixels are removed.");
        _minWidth = f.Slider("MinWidth (px)", 1, 4000, 1000, 10, hint: "The width never goes below this.");
        _shrink = f.Slider("ShrinkFactor", 0.5, 0.99, 0.95, 0.01, "0.00", "Each shrink step multiplies both sides by this. 0.95 = gentle.");
        _passes = f.Slider("MaxPasses", 1, 50, 25);
    }

    protected override ImageCompressionOptions BuildOptions() => new()
    {
        TargetSizeKilobytes = _target.Value,
        InitialQuality = (int)_initial.Value,
        MinQuality = (int)_min.Value,
        MinWidth = (int)_minWidth.Value,
        ShrinkFactor = Math.Round(_shrink.Value, 2),
        MaxPasses = (int)_passes.Value,
    };
}
