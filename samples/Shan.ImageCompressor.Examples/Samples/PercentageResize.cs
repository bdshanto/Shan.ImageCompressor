// dotnet run -- resize-percent
// Resize by a percentage of the current size, like Paint's "Percentage" option. Both sides scale, so proportions are kept.
// 50 = half, 200 = double. Cannot be combined with ResizeWidth/ResizeHeight.
namespace Shan.ImageCompressor.Examples.Samples;

internal static class PercentageResize
{
    public static Task Run(SampleInput input)
    {
        foreach (var percentage in new[] { 25.0, 50.0, 75.0, 150.0 })
        {
            var result = ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { ResizePercentage = percentage });
            Out.Show($"ResizePercentage = {percentage}", result);
        }

        var half = ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { ResizePercentage = 50 });
        Out.Save(half, "resized-50-percent");
        half.Content.Dispose();
        return Task.CompletedTask;
    }
}
