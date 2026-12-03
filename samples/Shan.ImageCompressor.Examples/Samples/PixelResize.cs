// dotnet run -- resize
// Resize by PIXELS, like Paint's Resize dialog with "Pixels" chosen.
//   ResizeWidthPixels   - Paint's "Horizontal": the new width in pixels
//   ResizeHeightPixels  - Paint's "Vertical": the new height in pixels
//   MaintainAspectRatio - Paint's checkbox (default true): give one side and the other follows; give both and it fits inside them
// Unlike MaxWidth/MaxHeight this can enlarge. The size you ask for is kept: to meet the target file size only JPEG quality is lowered.
// For resizing by percent instead, see PercentageResize.cs.
namespace Shan.ImageCompressor.Examples.Samples;

internal static class PixelResize
{
    public static Task Run(SampleInput input)
    {
        foreach (var (label, options) in new (string, ImageCompressionOptions)[]
        {
            ("800 px wide, height follows", new() { ResizeWidthPixels = 800 }),
            ("300 px tall, width follows", new() { ResizeHeightPixels = 300 }),
            ("fit inside 500 x 500 px", new() { ResizeWidthPixels = 500, ResizeHeightPixels = 500 }),
            ("exactly 500 x 500 px, stretched", new() { ResizeWidthPixels = 500, ResizeHeightPixels = 500, MaintainAspectRatio = false }),
            ("800 px wide, height unchanged", new() { ResizeWidthPixels = 800, MaintainAspectRatio = false }),
            ("2400 px wide (enlarge)", new() { ResizeWidthPixels = 2400 }),
            ("800 px wide and at most 100 KB", new() { ResizeWidthPixels = 800, TargetSizeKilobytes = 100 }),
        })
        {
            Out.Show(label, ImageCompressor.Compress(input.Bytes, options));
        }

        // A typical use: an exact 1024 x 768 copy for a web page.
        var result = ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions
        {
            ResizeWidthPixels = 1024,
            ResizeHeightPixels = 768,
            MaintainAspectRatio = false,
        });
        Out.Save(result, "resized-1024x768");
        result.Content.Dispose(); // the caller owns the returned stream
        return Task.CompletedTask;
    }
}
