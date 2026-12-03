// dotnet run -- resize-percent
// Resize by PERCENT, like Paint's Resize dialog with "Percentage" chosen. 100 = unchanged, 50 = half, 200 = double.
//   ResizeWidthPercent  - Paint's "Horizontal": the new width as a percent of the current width
//   ResizeHeightPercent - Paint's "Vertical": the new height as a percent of the current height
//   MaintainAspectRatio - Paint's checkbox (default true): give one and the other gets the same percent
// Use percent or pixels, not both. For resizing by pixels instead, see PixelResize.cs.
namespace Shan.ImageCompressor.Examples.Samples;

internal static class PercentageResize
{
    public static Task Run(SampleInput input)
    {
        foreach (var (label, options) in new (string, ImageCompressionOptions)[]
        {
            ("50 % (both sides)", new() { ResizeWidthPercent = 50 }),
            ("25 % (both sides)", new() { ResizeHeightPercent = 25 }),
            ("150 % (enlarge)", new() { ResizeWidthPercent = 150 }),
            ("50 % wide, 100 % tall (squeezed)", new() { ResizeWidthPercent = 50, MaintainAspectRatio = false }),
            ("50 % wide, 75 % tall", new() { ResizeWidthPercent = 50, ResizeHeightPercent = 75, MaintainAspectRatio = false }),
        })
        {
            Out.Show(label, ImageCompressor.Compress(input.Bytes, options));
        }

        var half = ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { ResizeWidthPercent = 50 });
        Out.Save(half, "resized-50-percent");
        half.Content.Dispose();
        return Task.CompletedTask;
    }
}
