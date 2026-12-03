// dotnet run -- output-format
// Auto (default): JPEG for opaque images, PNG when there is real transparency. Force one if you need to.
namespace Shan.ImageCompressor.Examples.Samples;

internal static class OutputFormatChoice
{
    public static Task Run(SampleInput input)
    {
        foreach (var format in new[] { OutputFormat.Auto, OutputFormat.Jpeg, OutputFormat.Png })
        {
            var result = ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { TargetSizeKilobytes = 200, Output = format });
            Out.Show($"Output = {format}", result);
        }
        return Task.CompletedTask;
    }
}
