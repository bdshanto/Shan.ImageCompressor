// dotnet run -- basic
// Compress an image to fit a file size. Anything already at or below the target comes back untouched (WasCompressed = false).
namespace Shan.ImageCompressor.Examples.Samples;

internal static class BasicCompression
{
    public static async Task Run(SampleInput input)
    {
        await using var file = new MemoryStream(input.Bytes);

        var result = await ImageCompressor.CompressAsync(file, new ImageCompressionOptions { TargetSizeKilobytes = 150 });

        Out.Show("compress to 150 KB or less", result);
        Out.Save(result, "basic");
    }
}
